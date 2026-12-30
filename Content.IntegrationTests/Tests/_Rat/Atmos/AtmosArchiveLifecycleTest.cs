#nullable enable
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests.Atmos;
using Content.Shared.Atmos;
using Content.Shared.Atmos.EntitySystems;
using Content.Shared.Atmos.Reactions;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._Rat.Atmos;

[TestFixture]
public sealed class AtmosArchiveLifecycleTest : AtmosTest
{
    // Existing airtight cross-shaped map: left → neighbor → hub is a real row of floor tiles.
    protected override ResPath? TestMapPath => new("Maps/Test/Atmospherics/tile_atmosphere_test_x.yml");
    private static readonly Vector2i Left = new(1, -3);
    private static readonly Vector2i Neighbor = new(2, -3);
    private static readonly Vector2i Hub = new(3, -3);

    [SidedDependency(Side.Server)] private readonly SharedMapSystem _map = default!;
    [SidedDependency(Side.Server)] private readonly ITileDefinitionManager _tileDefinitions = default!;

    // Same read-only tile inspection as the existing AirtightTest and AtmosTest fixtures.
    private TileAtmosphere GetTile(Vector2i indices) => RelevantAtmos.Comp.Tiles[indices];

    private static int Bits(float value) => BitConverter.SingleToInt32Bits(value);

    private static int[] MoleBits(GasMixture mixture) => Enumerable.Range(0, Atmospherics.AdjustedNumberOfGases)
        .Select(index => Bits(mixture.GetMoles(index))).ToArray();

    private static void AssertSnapshot(GasMixture actual, GasMixture expected)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Bits(actual.Temperature), Is.EqualTo(Bits(expected.Temperature)));
            Assert.That(Bits(actual.Volume), Is.EqualTo(Bits(expected.Volume)));
            Assert.That(actual.Immutable, Is.EqualTo(expected.Immutable));
            // Include SIMD padding through the public GetMoles API, not direct backing-array access.
            Assert.That(MoleBits(actual), Is.EqualTo(MoleBits(expected)));
            Assert.That(actual.ReactionResults.Select(Bits).ToArray(), Is.EqualTo(expected.ReactionResults.Select(Bits).ToArray()));
        }
    }

    private void InitAtmos() => SAtmos.RunProcessingFull(ProcessEnt, MapData.Grid.Owner, SAtmos.AtmosTickRate);

    private void RunActiveStage() =>
        Assert.That(SAtmos.RunProcessingStage(ProcessEnt, AtmosphereProcessingState.ActiveTiles), Is.True);

    private void Revalidate() =>
        Assert.That(SAtmos.RunProcessingStage(ProcessEnt, AtmosphereProcessingState.Revalidate), Is.True);

    private EntityUid SpawnWall(Vector2i coords) => SSpawnAtPosition("WallSolid",
        new EntityCoordinates(ProcessEnt, new Vector2(coords.X + 0.5f, coords.Y + 0.5f)));

    private void SettleEmptyMap()
    {
        InitAtmos();
        // The empty enclosed map has no gas exchange, so there is no reason to retain active tiles.
        for (var i = 0; i < 20 && RelevantAtmos.Comp.ActiveTilesCount > 0; i++)
            InitAtmos();
        Assert.That(RelevantAtmos.Comp.ActiveTilesCount, Is.Zero, "Fixture must begin without unrelated active tiles.");
    }

    private GasMixture Fill(Vector2i coords, float nitrogen, float temperature, bool excite = false)
    {
        var air = SAtmos.GetTileMixture(ProcessEnt, null, coords, excite)!;
        Assert.That(air, Is.Not.Null);
        Assert.That(air.Immutable, Is.False);
        air.Clear();
        air.SetMoles(Gas.Nitrogen, nitrogen);
        air.Temperature = temperature;
        return air;
    }

    private void Excite(Vector2i coords) =>
        Assert.That(SAtmos.GetTileMixture(ProcessEnt, null, coords, true), Is.Not.Null);

    private void ResetMutableAir()
    {
        // Use the ordinary atmos API so restored tiles don't exchange with unrelated gas while archiving.
        foreach (var mixture in SAtmos.GetAllMixtures(RelevantAtmos.Owner))
        {
            if (mixture.Immutable)
                continue;
            mixture.Clear();
            mixture.Temperature = Atmospherics.T20C;
        }
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void SameCycleNeighborRefreshMatchesLiveMixtureAfterEarlierShare()
    {
        // Finish the loaded map's current cycle before adding walls; new invalidations otherwise
        // may not be processed until the next Revalidate stage.
        SettleEmptyMap();
        // Turn the hub into another leaf facing Neighbor, rather than touching any internal queue/adjacency.
        var wallTiles = new[] { Hub + new Vector2i(1, 0), Hub + new Vector2i(0, 1), Hub + new Vector2i(0, -1) };
        foreach (var wallTile in wallTiles)
        {
            var wall = SpawnWall(wallTile);
            Assert.That(SComp<TransformComponent>(wall).Anchored, Is.True, $"Wall at {wallTile} must be anchored.");
            Assert.That(SAtmos.IsTileAirBlocked(ProcessEnt.Owner, wallTile, mapGridComp: ProcessEnt.Comp3),
                Is.True, $"Wall at {wallTile} must be airtight before revalidation.");
        }
        Revalidate();
        SettleEmptyMap();
        foreach (var wallTile in wallTiles)
        {
            Assert.That(SAtmos.IsTileAirBlockedCached(RelevantAtmos, wallTile),
                Is.True, $"Wall at {wallTile} must be registered by revalidation.");
        }

        var left = GetTile(Left);
        var neighbor = GetTile(Neighbor);
        var hub = GetTile(Hub);
        Assert.That(left.AdjacentBits, Is.EqualTo(AtmosDirection.East));
        Assert.That(hub.AdjacentBits, Is.EqualTo(AtmosDirection.West));
        Assert.That(neighbor.AdjacentBits, Is.EqualTo(AtmosDirection.East | AtmosDirection.West));
        Assert.That(left.AdjacentTiles, Does.Contain(neighbor));
        Assert.That(hub.AdjacentTiles, Does.Contain(neighbor));

        // Warm the center's archive using public processing before the actual comparison.
        Excite(Neighbor);
        SettleEmptyMap();
        var retained = neighbor.AirArchived!;
        Assert.That(retained, Is.Not.Null);
        Assert.That(retained.Immutable, Is.False);

        // Identical end mixtures make the result independent of which one is visited first.
        var leftAir = Fill(Left, 100.125f, 317.5f);
        var neighborAir = Fill(Neighbor, 10.25f, 296.125f);
        Fill(Hub, 100.125f, 317.5f);
        // Populate a live reaction result using the supported reaction API without a location.
        // Refilling the gas changes the mixture but doesn't manually edit any archive state.
        neighborAir.Clear();
        neighborAir.SetMoles(Gas.Oxygen, 60f);
        neighborAir.SetMoles(Gas.Plasma, 20f);
        neighborAir.Temperature = 1000f;
        SAtmos.React(neighborAir, null);
        var fireResult = neighborAir.ReactionResults[(byte) GasReaction.Fire];
        Assert.That(fireResult, Is.GreaterThan(0f));
        Fill(Neighbor, 10.25f, 296.125f);

        // Independent, fresh test-owned tiles and the public Share operation compute the exact gas
        // bits immediately after the first leaf shares with the center. No private Archive invocation.
        var expectedLeaf = new GasMixture(leftAir);
        var modelLeaf = new TileAtmosphere(EntityUid.Invalid, Left, new GasMixture(leftAir));
        var modelNeighbor = new TileAtmosphere(EntityUid.Invalid, Neighbor, new GasMixture(neighborAir));
        SAtmos.Share(modelLeaf, modelNeighbor, 1);
        var expectedAfterFirst = new GasMixture(modelNeighbor.Air!);
        Assert.That(expectedAfterFirst.GetMoles(Gas.Nitrogen), Is.GreaterThan(neighborAir.GetMoles(Gas.Nitrogen)));

        var cycle = RelevantAtmos.Comp.UpdateCounter;
        Assert.That(neighbor.CurrentCycle, Is.LessThan(cycle));
        Excite(Left);
        Excite(Hub);
        Assert.That(RelevantAtmos.Comp.ActiveTilesCount, Is.EqualTo(2));
        Assert.That(neighbor.Excited, Is.False);
        // The real stage snapshots its active set. Both leaves execute, center is only archived by each.
        RunActiveStage();

        Assert.That(left.CurrentCycle, Is.EqualTo(cycle));
        Assert.That(hub.CurrentCycle, Is.EqualTo(cycle));
        Assert.That(neighbor.CurrentCycle, Is.LessThan(cycle));
        Assert.That(neighbor.ArchivedCycle, Is.EqualTo(cycle));
        Assert.That(neighbor.AirArchived, Is.SameAs(retained));
        AssertSnapshot(neighbor.AirArchived!, expectedAfterFirst);
        AssertSnapshot(left.AirArchived!, expectedLeaf);
        AssertSnapshot(hub.AirArchived!, expectedLeaf);
        Assert.That(neighbor.AirArchived, Is.Not.SameAs(neighborAir));
        Assert.That(neighbor.AirArchived, Is.Not.SameAs(left.AirArchived));
        Assert.That(neighborAir.GetMoles(Gas.Nitrogen), Is.GreaterThan(expectedAfterFirst.GetMoles(Gas.Nitrogen)),
            "Both shares must have changed the center; an archive aliased to live gas would now be wrong.");
        Assert.That(Bits(neighborAir.ReactionResults[(byte) GasReaction.Fire]), Is.EqualTo(Bits(fireResult)));
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void AirtightWallRemovalRecreatesIndependentArchive()
    {
        SettleEmptyMap();
        var oldAir = Fill(Neighbor, 26.125f, 303.25f, true);
        var expected = new GasMixture(oldAir);
        RunActiveStage();
        var oldArchive = GetTile(Neighbor).AirArchived!;
        AssertSnapshot(oldArchive, expected);
        // Real airtight revalidation clears an existing mutable tile's gas and archive.
        var wall = SpawnWall(Neighbor);
        Revalidate();
        var blocked = GetTile(Neighbor);
        Assert.That(blocked.Air, Is.Null);
        Assert.That(blocked.AirArchived, Is.Null);
        Assert.That(blocked.ArchivedCycle, Is.Zero);

        SDeleteNow(wall);
        Revalidate();
        var restored = GetTile(Neighbor);
        Assert.That(restored.Air, Is.Not.Null);
        Assert.That(restored.Air, Is.Not.SameAs(oldAir));
        Assert.That(restored.Air!.Immutable, Is.False);
        Assert.That(restored.AirArchived, Is.Null);
        ResetMutableAir();
        var expectedRestored = new GasMixture(restored.Air);
        Excite(Neighbor);
        RunActiveStage();
        Assert.That(restored.AirArchived, Is.Not.SameAs(oldArchive));
        AssertSnapshot(restored.AirArchived!, expectedRestored);
        AssertSnapshot(oldArchive, expected);
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void ExposedMapGasIsNeverMutatedAndPlatingDetachesMapArchive()
    {
        SettleEmptyMap();
        var originalAir = GetTile(Neighbor).Air!;
        // Lattice uses the immutable map-atmosphere mixture; actual revalidation changes ownership.
        _map.SetTile(MapData.Grid, Neighbor, new Tile(_tileDefinitions["Lattice"].TileId));
        Revalidate();
        var exposed = GetTile(Neighbor);
        Assert.That(exposed.MapAtmosphere, Is.True);
        Assert.That(exposed.Air, Is.Not.Null);
        var mapAir = exposed.Air!;
        Assert.That(mapAir.Immutable, Is.True);
        Assert.That(mapAir, Is.Not.SameAs(originalAir));
        var expectedArchive = new GasMixture(mapAir);
        var expectedMapMoles = MoleBits(mapAir);
        var expectedMapTemperature = Bits(mapAir.Temperature);
        var expectedMapVolume = Bits(mapAir.Volume);
        Assert.That(GetTile(Left).AdjacentTiles, Does.Contain(exposed));
        Fill(Left, 25.25f, 312.125f, true);
        RunActiveStage();
        var mapArchive = exposed.AirArchived!;
        Assert.That(mapArchive, Is.Not.SameAs(mapAir));
        AssertSnapshot(mapArchive, expectedArchive);
        Assert.That(MoleBits(mapAir), Is.EqualTo(expectedMapMoles));
        Assert.That(Bits(mapAir.Temperature), Is.EqualTo(expectedMapTemperature));
        Assert.That(Bits(mapAir.Volume), Is.EqualTo(expectedMapVolume));

        _map.SetTile(MapData.Grid, Neighbor, new Tile(_tileDefinitions["Plating"].TileId));
        Revalidate();
        var restored = GetTile(Neighbor);
        Assert.That(restored.MapAtmosphere, Is.False);
        Assert.That(restored.Air, Is.Not.Null);
        Assert.That(restored.Air!.Immutable, Is.False);
        Assert.That(restored.AirArchived, Is.Null);
        ResetMutableAir();
        var expectedRestored = new GasMixture(restored.Air);
        Excite(Neighbor);
        RunActiveStage();
        Assert.That(restored.AirArchived, Is.Not.SameAs(mapArchive));
        AssertSnapshot(restored.AirArchived!, expectedRestored);
        AssertSnapshot(mapArchive, expectedArchive);
        Assert.That(mapAir.Immutable, Is.True);
        Assert.That(MoleBits(mapAir), Is.EqualTo(expectedMapMoles));
    }
}
