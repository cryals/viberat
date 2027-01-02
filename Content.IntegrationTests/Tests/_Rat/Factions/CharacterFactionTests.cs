using System.Collections.Generic;
using System.Linq;
using Content.Client._Rat.Factions.UI;
using Content.IntegrationTests.Fixtures;
using Content.Server.Database;
using Content.Server.GameTicking.Events;
using Content.Server.Preferences.Managers;
using Content.Shared._Rat.Factions;
using Content.Shared.GameTicking;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Log;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Manager;
using Robust.UnitTesting;

namespace Content.IntegrationTests.Tests._Rat.Factions;

[TestFixture]
public sealed class CharacterFactionTests : GameTest
{
    private static readonly ProtoId<CharacterFactionPrototype> AlphaFactionId = "MajorFactionAlpha";
    private static readonly ProtoId<JobPrototype> AlphaJobId = "FactionMajorAlphaOperative";
    private static readonly ProtoId<JobPrototype> BetaJobId = "FactionMajorBetaTrooper";

    [TestPrototypes]
    private const string TestPrototypes = @"
- type: playTimeTracker
  id: TestDisabledFactionTracker

- type: characterFaction
  id: TestDisabledFaction
  name: character-faction-minor-epsilon-name
  summary: character-faction-minor-epsilon-summary
  description: character-faction-minor-epsilon-description
  factionType: Minor
  illustration: /Textures/_Rat/Interface/Factions/minor_epsilon.png
  enabled: false

- type: job
  id: TestDisabledFactionJob
  name: job-name-faction-minor-epsilon-scout
  description: job-description-faction-minor-epsilon-scout
  playTimeTracker: TestDisabledFactionTracker
  faction: TestDisabledFaction
";

    private static ServerDbSqlite GetSqliteDb(RobustIntegrationTest.ServerIntegrationInstance server, out SqliteConnection conn)
    {
        var cfg = server.ResolveDependency<IConfigurationManager>();
        var serialization = server.ResolveDependency<ISerializationManager>();
        var opsLog = server.ResolveDependency<ILogManager>().GetSawmill("db.ops");
        var builder = new DbContextOptionsBuilder<SqliteServerDbContext>();
        conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();
        builder.UseSqlite(conn);
        return new ServerDbSqlite(() => builder.Options, true, cfg, true, opsLog, serialization, false);
    }

    [Test]
    public async Task TestPlaceholderFactionsAndExampleRolesExist()
    {
        var pair = Pair;
        var server = pair.Server;

        await server.WaitAssertion(() =>
        {
            var protoMan = server.ResolveDependency<IPrototypeManager>();
            var factionSys = server.EntMan.System<SharedCharacterFactionSystem>();

            var majors = factionSys.GetSortedFactions(CharacterFactionType.Major);
            var minors = factionSys.GetSortedFactions(CharacterFactionType.Minor)
                .Where(f => f.ID != "TestDisabledFaction")
                .ToList();

            Assert.Multiple(() =>
            {
                Assert.That(majors, Has.Count.EqualTo(2));
                Assert.That(minors, Has.Count.EqualTo(3));

                foreach (var faction in majors.Concat(minors))
                {
                    Assert.That(faction.Enabled, Is.True, $"Placeholder faction {faction.ID} should be enabled.");
                    var matchingJobs = protoMan.EnumeratePrototypes<JobPrototype>()
                        .Where(j => j.Faction == faction.ID)
                        .ToList();
                    Assert.That(matchingJobs, Has.Count.GreaterThanOrEqualTo(1),
                        $"Faction {faction.ID} must have at least one example role.");
                }
            });
        });
    }

    [Test]
    public async Task TestDatabaseModelsHaveNoPendingChangesAndSqliteUpgradeWorks()
    {
        var pair = Pair;
        var server = pair.Server;

        // Verify Postgres snapshot has zero pending model changes without requiring a live Postgres instance.
        var pgOptions = new DbContextOptionsBuilder<PostgresServerDbContext>()
            .UseNpgsql("Host=localhost;Database=unused")
            .Options;
        await using (var pgCtx = new PostgresServerDbContext(pgOptions))
        {
            Assert.That(pgCtx.Database.HasPendingModelChanges(), Is.False,
                "PostgresServerDbContext has pending model changes.");
        }

        // Verify SQLite upgrade from previous migration -> CharacterFaction -> Down rollback.
        using var conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();
        var sqliteOptions = new DbContextOptionsBuilder<SqliteServerDbContext>()
            .UseSqlite(conn)
            .Options;

        await using (var ctx = new SqliteServerDbContext(sqliteOptions))
        {
            Assert.That(ctx.Database.HasPendingModelChanges(), Is.False,
                "SqliteServerDbContext has pending model changes.");

            var migrator = ctx.GetService<IMigrator>();
            await migrator.MigrateAsync("20260720112538_UploadedResourceLogDateIndex");
            await migrator.MigrateAsync("20270102200000_CharacterFaction");
            await migrator.MigrateAsync("20260720112538_UploadedResourceLogDateIndex");
            await migrator.MigrateAsync("20270102200000_CharacterFaction");
        }

        // Verify profile faction roundtrips cleanly through ServerDbSqlite and ServerPreferencesManager.
        var db = GetSqliteDb(server, out var roundtripConn);
        using var _ = roundtripConn;
        var preferences = (ServerPreferencesManager) server.ResolveDependency<IServerPreferencesManager>();
        var userId = new NetUserId(Guid.NewGuid());
        var profile = new HumanoidCharacterProfile()
            .WithName("Faction Persistence Tester")
            .WithFaction("MajorFactionAlpha");

        await db.InitPrefsAsync(userId, profile);
        var loadedPrefs = await db.GetPlayerPreferencesAsync(userId);
        Assert.That(loadedPrefs, Is.Not.Null);

        await server.WaitAssertion(() =>
        {
            var converted = preferences.ConvertProfiles(loadedPrefs!.Profiles.Single(p => p.Slot == 0));
            Assert.That(converted.Faction, Is.EqualTo(new ProtoId<CharacterFactionPrototype>("MajorFactionAlpha")));
            Assert.That(converted.MemberwiseEquals(profile), Is.True);
        });
    }

    [Test]
    public async Task TestFactionLockImmutabilityDisabledRejectionAndJobRestrictions()
    {
        var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;

        var prefsManager = (ServerPreferencesManager) server.ResolveDependency<IServerPreferencesManager>();
        var protoMan = server.ResolveDependency<IPrototypeManager>();
        var session = pair.Player!;
        var userId = session.UserId;

        await server.WaitAssertion(() =>
        {
            var factionSys = server.EntMan.System<SharedCharacterFactionSystem>();
            var alphaJob = protoMan.Index(AlphaJobId);
            var betaJob = protoMan.Index(BetaJobId);

            // Randomize preserves locked faction.
            var bound = new HumanoidCharacterProfile().WithFaction("MajorFactionAlpha");
            var randomized = HumanoidCharacterProfile.Random(HumanoidCharacterProfile.RandomizeConfigAll, bound);
            Assert.That(randomized.Faction, Is.EqualTo(new ProtoId<CharacterFactionPrototype>("MajorFactionAlpha")));

            // Before joining a faction, faction roles are blocked and stripped from JobPriorities.
            var noFactionProfile = new HumanoidCharacterProfile()
                .WithFaction(null)
                .WithJobPriority("FactionMajorAlphaOperative", JobPriority.High);
            Assert.That(factionSys.IsJobAllowed(alphaJob, noFactionProfile, out _), Is.False);
            Assert.That(noFactionProfile.Validated(session, server.InstanceDependencyCollection).JobPriorities.ContainsKey("FactionMajorAlphaOperative"), Is.False);

            // Disabled faction cannot be joined via IsFactionJoinable.
            Assert.That(factionSys.IsFactionJoinable("TestDisabledFaction"), Is.False);
            Assert.That(factionSys.IsFactionJoinable("MajorFactionAlpha"), Is.True);

            // Role allowed only for matching faction.
            Assert.That(factionSys.IsJobAllowed(alphaJob, bound, out _), Is.True);
            Assert.That(factionSys.IsJobAllowed(betaJob, bound, out _), Is.False);
        });

        // Use a fresh slot to verify server-authoritative disabled rejection and permanent immutability.
        const int testSlot = 1;
        Task setTask = Task.CompletedTask;

        // 1. Attempt to create slot with disabled faction -> rejected (Faction reset to null).
        await server.WaitPost(() =>
        {
            var disabledAttempt = new HumanoidCharacterProfile()
                .WithName("Disabled Attempt")
                .WithFaction("TestDisabledFaction")
                .WithJobPriority("TestDisabledFactionJob", JobPriority.High);
            setTask = prefsManager.SetProfile(userId, testSlot, disabledAttempt);
        });
        await setTask;

        HumanoidCharacterProfile storedAfterDisabled = default!;
        await server.WaitAssertion(() =>
        {
            storedAfterDisabled = prefsManager.GetPreferences(userId).GetProfile(testSlot);
            Assert.That(storedAfterDisabled.Faction, Is.Null);
            Assert.That(storedAfterDisabled.JobPriorities.ContainsKey("TestDisabledFactionJob"), Is.False);
        });

        // 2. Join enabled faction MajorFactionAlpha -> accepted and locked.
        await server.WaitPost(() =>
        {
            var joinAlpha = storedAfterDisabled
                .WithFaction("MajorFactionAlpha")
                .WithJobPriority("FactionMajorAlphaOperative", JobPriority.High)
                .WithJobPriority("FactionMajorBetaTrooper", JobPriority.Medium);
            setTask = prefsManager.SetProfile(userId, testSlot, joinAlpha);
        });
        await setTask;

        HumanoidCharacterProfile storedAlpha = default!;
        await server.WaitAssertion(() =>
        {
            storedAlpha = prefsManager.GetPreferences(userId).GetProfile(testSlot);
            Assert.That(storedAlpha.Faction, Is.EqualTo(new ProtoId<CharacterFactionPrototype>("MajorFactionAlpha")));
            Assert.That(storedAlpha.JobPriorities.ContainsKey("FactionMajorAlphaOperative"), Is.True);
            Assert.That(storedAlpha.JobPriorities.ContainsKey("FactionMajorBetaTrooper"), Is.False);
        });

        // 3. Attempt to switch locked faction to MajorFactionBeta -> rejected, stays MajorFactionAlpha.
        await server.WaitPost(() =>
        {
            var switchAttempt = storedAlpha
                .WithFaction("MajorFactionBeta")
                .WithJobPriority("FactionMajorBetaTrooper", JobPriority.High);
            setTask = prefsManager.SetProfile(userId, testSlot, switchAttempt);
        });
        await setTask;

        HumanoidCharacterProfile storedAfterSwitch = default!;
        await server.WaitAssertion(() =>
        {
            storedAfterSwitch = prefsManager.GetPreferences(userId).GetProfile(testSlot);
            Assert.That(storedAfterSwitch.Faction, Is.EqualTo(new ProtoId<CharacterFactionPrototype>("MajorFactionAlpha")));
            Assert.That(storedAfterSwitch.JobPriorities.ContainsKey("FactionMajorBetaTrooper"), Is.False);
        });

        // 4. Attempt to clear locked faction back to null -> rejected, stays MajorFactionAlpha.
        await server.WaitPost(() =>
        {
            var clearAttempt = storedAfterSwitch.WithFaction(null);
            setTask = prefsManager.SetProfile(userId, testSlot, clearAttempt);
        });
        await setTask;

        await server.WaitAssertion(() =>
        {
            var storedAfterClear = prefsManager.GetPreferences(userId).GetProfile(testSlot);
            Assert.That(storedAfterClear.Faction, Is.EqualTo(new ProtoId<CharacterFactionPrototype>("MajorFactionAlpha")));

            // 5. Server role-gating events respect the player's locked faction.
            var allowAlphaEv = new IsRoleAllowedEvent(session, [AlphaJobId], null);
            server.EntMan.EventBus.RaiseEvent(EventSource.Local, ref allowAlphaEv);
            Assert.That(allowAlphaEv.Cancelled, Is.False);

            var allowBetaEv = new IsRoleAllowedEvent(session, [BetaJobId], null);
            server.EntMan.EventBus.RaiseEvent(EventSource.Local, ref allowBetaEv);
            Assert.That(allowBetaEv.Cancelled, Is.True);

            var disallowed = new HashSet<ProtoId<JobPrototype>>();
            var disallowedEv = new GetDisallowedJobsEvent(session, disallowed);
            server.EntMan.EventBus.RaiseEvent(EventSource.Local, ref disallowedEv);
            Assert.That(disallowed.Contains(AlphaJobId), Is.False);
            Assert.That(disallowed.Contains(BetaJobId), Is.True);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task TestFactionSelectionUiCardsAndDisabledLock()
    {
        var pair = Pair;
        var client = pair.Client;

        await client.WaitAssertion(() =>
        {
            var window = new FactionSelectionWindow();
            ProtoId<CharacterFactionPrototype>? joined = null;
            window.OnFactionSelected += id => joined = id;

            window.OpenCenteredClamped();

            var cards = window.Cards;
            Assert.That(cards, Has.Count.EqualTo(6)); // 2 major + 3 minor + TestDisabledFaction

            var disabledCard = cards.Single(c => c.FactionId == "TestDisabledFaction");
            Assert.That(disabledCard.IsJoinDisabled, Is.True);
            Assert.That(disabledCard.IsDisabledBadgeVisible, Is.True);
            Assert.That(disabledCard.HasDesaturationShader, Is.True);

            var enabledCard = cards.Single(c => c.FactionId == AlphaFactionId);
            Assert.That(enabledCard.IsJoinDisabled, Is.False);
            Assert.That(enabledCard.IsDisabledBadgeVisible, Is.False);
            Assert.That(enabledCard.HasDesaturationShader, Is.False);

            // Description window opens for both enabled and disabled factions without error.
            var descWindow = new FactionDescriptionWindow();
            var protoMan = client.ResolveDependency<IPrototypeManager>();
            descWindow.SetFaction(protoMan.Index(AlphaFactionId));
            descWindow.OpenCenteredClamped();
            Assert.That(descWindow.DisplayedRoleCount, Is.GreaterThanOrEqualTo(1));
            descWindow.Close();

            Assert.That(joined, Is.Null);
            window.Close();
        });
    }

    [Test]
    public async Task TestSpawnGrantsCharacterFactionComponent()
    {
        var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var session = pair.Player!;

        await server.WaitAssertion(() =>
        {
            var mob = server.EntMan.SpawnAtPosition("MobHuman", map.GridCoords);
            var profile = new HumanoidCharacterProfile()
                .WithName("Spawned Operative")
                .WithFaction("MajorFactionAlpha");

            var spawnEv = new PlayerSpawnCompleteEvent(
                mob,
                session,
                "FactionMajorAlphaOperative",
                lateJoin: true,
                silent: true,
                joinOrder: 1,
                EntityUid.Invalid,
                profile);
            server.EntMan.EventBus.RaiseLocalEvent(mob, spawnEv, broadcast: true);

            var factionSys = server.EntMan.System<SharedCharacterFactionSystem>();
            Assert.That(server.EntMan.TryGetComponent<CharacterFactionComponent>(mob, out var comp), Is.True);
            Assert.That(comp!.Faction, Is.EqualTo(new ProtoId<CharacterFactionPrototype>("MajorFactionAlpha")));
            Assert.That(factionSys.HasFaction(mob, "MajorFactionAlpha"), Is.True);
            Assert.That(factionSys.HasFaction(mob, "MajorFactionBeta"), Is.False);
        });

        await pair.CleanReturnAsync();
    }
}
