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

    /// <summary>
    /// Ensures deleting a split grid evicts only its own cable cache without clearing retained console views.
    /// </summary>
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

            var system = SEntMan.System<PowerMonitoringConsoleSystem>();
            var remainingChunks = SComp<PowerMonitoringCableNetworksComponent>(console).AllChunks;
            Assert.That(system.HasGridCableCache(grid.Owner, remainingChunks), Is.True);
            Assert.That(system.HasGridCableCache(split), Is.True, "Split has no console but still owns a cable cache");

            // Obtain the existing cache through a real console, then remove the console.
            // Retaining its view lets us check that eviction does not clear a shared dictionary.
            var splitConsole = SSpawnAtPosition(ConsolePrototype, SComp<TransformComponent>(cable).Coordinates);
            Assert.That(SComp<TransformComponent>(splitConsole).GridUid, Is.EqualTo(split));
            var splitChunks = SComp<PowerMonitoringCableNetworksComponent>(splitConsole).AllChunks;
            Assert.That(splitChunks, Is.Not.Empty);
            Assert.That(system.HasGridCableCache(split, splitChunks), Is.True);
            SEntMan.DeleteEntity(splitConsole);
            Assert.That(system.HasGridCableCache(split, splitChunks), Is.True);
            Assert.That(splitChunks, Is.Not.Empty);

            SEntMan.DeleteEntity(split);

            Assert.That(system.HasGridCableCache(split), Is.False);
            Assert.That(system.HasGridCableCache(grid.Owner, remainingChunks), Is.True);
            Assert.That(SComp<PowerMonitoringCableNetworksComponent>(console).AllChunks, Is.SameAs(remainingChunks));
            Assert.That(splitChunks, Is.Not.Empty, "Eviction must not clear a cache dictionary another object could still hold");

            SEntMan.DeleteEntity(grid.Owner);
            Assert.That(system.HasGridCableCache(grid.Owner), Is.False);
        }
        finally
        {
            _map.DeleteMap(mapId);
        }
    }
}
