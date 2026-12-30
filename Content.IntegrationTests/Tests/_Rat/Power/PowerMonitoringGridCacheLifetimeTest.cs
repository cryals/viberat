using System.Collections.Generic;
using System.Reflection;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.Power.EntitySystems;
using Content.Shared.Power;
using Robust.Shared;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Rat.Power;

[TestFixture]
public sealed class PowerMonitoringGridCacheLifetimeTest : GameTest
{
    private const string ConsolePrototype = "PowerMonitoringLifetimeTestConsole";

    [TestPrototypes]
    private const string Prototypes =
        $"""
        - type: entity
          id: {ConsolePrototype}
          components:
          - type: Transform
            anchored: true
          - type: PowerMonitoringConsole
          - type: PowerMonitoringCableNetworks
        """;

    [SidedDependency(Side.Server)] private readonly SharedMapSystem _map = default!;

    [Test]
    [RunOnSide(Side.Server)]
    [EnsureCVar(Side.Server, typeof(CVars), nameof(CVars.GridSplitting), true)]
    public void DeletingSplitGridEvictsOnlyThatCache()
    {
        _map.CreateMap(out var mapId);
        try
        {
            var grid = _map.CreateGridEntity(mapId);
            for (var x = 0; x < 5; x++)
                _map.SetTile(grid, new Vector2i(x, 0), new Tile(1));

            var cable = SSpawnAtPosition("CableHV", new EntityCoordinates(grid.Owner, .5f, .5f));
            SSpawnAtPosition("CableMV", new EntityCoordinates(grid.Owner, 3.5f, .5f));
            var console = SSpawnAtPosition(ConsolePrototype, new EntityCoordinates(grid.Owner, 4.5f, .5f));

            _map.SetTile(grid, new Vector2i(1, 0), Tile.Empty);
            var split = SComp<TransformComponent>(cable).GridUid!.Value;
            Assert.That(split, Is.Not.EqualTo(grid.Owner));
            Assert.That(SComp<TransformComponent>(console).GridUid, Is.EqualTo(grid.Owner));

            // This cache has no public diagnostic API. Inspect its actual retention
            // without adding a production-only testing hook.
            var field = typeof(PowerMonitoringConsoleSystem).GetField(
                "_gridPowerCableChunks", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            var caches = (Dictionary<EntityUid, Dictionary<Vector2i, PowerCableChunk>>) field!
                .GetValue(SEntMan.System<PowerMonitoringConsoleSystem>())!;
            var splitChunks = caches[split];
            var remainingChunks = caches[grid.Owner];

            Assert.That(splitChunks, Is.Not.Empty, "Split has no console but still owns a cable cache");
            Assert.That(remainingChunks, Is.SameAs(SComp<PowerMonitoringCableNetworksComponent>(console).AllChunks));

            SEntMan.DeleteEntity(split);

            Assert.That(caches.ContainsKey(split), Is.False);
            Assert.That(caches[grid.Owner], Is.SameAs(remainingChunks));
            Assert.That(SComp<PowerMonitoringCableNetworksComponent>(console).AllChunks, Is.SameAs(remainingChunks));
            Assert.That(splitChunks, Is.Not.Empty, "Eviction must not clear a cache dictionary another object could still hold");

            SEntMan.DeleteEntity(grid.Owner);
            Assert.That(caches.ContainsKey(grid.Owner), Is.False);
        }
        finally
        {
            _map.DeleteMap(mapId);
        }
    }
}
