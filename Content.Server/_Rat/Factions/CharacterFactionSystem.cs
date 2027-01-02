using System.Collections.Immutable;
using Content.Server.GameTicking.Events;
using Content.Server.Preferences.Managers;
using Content.Server.Station.Events;
using Content.Shared._Rat.Factions;
using Content.Shared.GameTicking;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server._Rat.Factions;

/// <summary>
/// Server-authoritative faction role enforcement and spawn-time <see cref="CharacterFactionComponent"/> assignment.
/// </summary>
public sealed partial class CharacterFactionSystem : SharedCharacterFactionSystem
{
    [Dependency] private IServerPreferencesManager _preferences = default!;

    private ImmutableArray<JobPrototype> _factionRestrictedJobs = [];

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);
        SubscribeLocalEvent<StationJobsGetCandidatesEvent>(OnStationJobsGetCandidates);
        SubscribeLocalEvent<IsRoleAllowedEvent>(OnIsRoleAllowed);
        SubscribeLocalEvent<GetDisallowedJobsEvent>(OnGetDisallowedJobs);
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete);

        CacheFactionJobs();
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs ev)
    {
        if (ev.WasModified<JobPrototype>())
            CacheFactionJobs();
    }

    private void CacheFactionJobs()
    {
        var builder = ImmutableArray.CreateBuilder<JobPrototype>();
        foreach (var job in ProtoMan.EnumeratePrototypes<JobPrototype>())
        {
            if (job.Faction != null)
                builder.Add(job);
        }

        _factionRestrictedJobs = builder.ToImmutable();
    }

    private HumanoidCharacterProfile? GetSelectedProfile(NetUserId userId)
    {
        return _preferences.TryGetCachedPreferences(userId, out var prefs)
            ? prefs.SelectedCharacter
            : null;
    }

    private void OnStationJobsGetCandidates(ref StationJobsGetCandidatesEvent ev)
    {
        var profile = GetSelectedProfile(ev.Player);

        for (var i = ev.Jobs.Count - 1; i >= 0; i--)
        {
            if (!IsJobAllowed(ev.Jobs[i], profile, out _))
                ev.Jobs.RemoveSwap(i);
        }
    }

    private void OnIsRoleAllowed(ref IsRoleAllowedEvent ev)
    {
        if (ev.Cancelled || ev.Jobs is null)
            return;

        var profile = GetSelectedProfile(ev.Player.UserId);
        foreach (var jobId in ev.Jobs)
        {
            if (!IsJobAllowed(jobId, profile, out _))
            {
                ev.Cancelled = true;
                return;
            }
        }
    }

    private void OnGetDisallowedJobs(ref GetDisallowedJobsEvent ev)
    {
        var profile = GetSelectedProfile(ev.Player.UserId);
        foreach (var job in _factionRestrictedJobs)
        {
            if (!IsJobAllowed(job, profile, out _))
                ev.Jobs.Add(job.ID);
        }
    }

    private void OnPlayerSpawnComplete(PlayerSpawnCompleteEvent args)
    {
        ProtoId<CharacterFactionPrototype>? faction = null;

        if (args.JobId != null
            && ProtoMan.TryIndex<JobPrototype>(args.JobId, out var jobProto)
            && jobProto.Faction != null
            && ProtoMan.HasIndex(jobProto.Faction.Value))
        {
            faction = jobProto.Faction.Value;
        }
        else if (args.Profile.Faction != null && ProtoMan.HasIndex(args.Profile.Faction.Value))
        {
            faction = args.Profile.Faction.Value;
        }

        if (faction != null)
            SetFaction(args.Mob, faction.Value);
    }
}
