using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Rat.NPC;

// Pins the exact query order relied on by BuildBreadcrumbs, using real fixtures and both overloads.
[TestFixture]
public sealed class TileLookupOrderTest : GameTest
{
    [SidedDependency(Side.Server)] private SharedMapSystem _map = default!;
    [SidedDependency(Side.Server)] private EntityLookupSystem _lookup = default!;

    [Test]
    public async Task ReusedTileSetRetainsLegacyIterationOrder()
    {
        var map = await CreateTestMap();
        var grid = map.Grid;
        await Server.WaitAssertion(() =>
        {
            for (var x = -1; x <= 2; x++)
                _map.SetTile(grid, new Vector2i(x, 0), map.Tile.Tile);

            var crowd = new List<EntityUid>();
            for (var i = 0; i < 10; i++)
                crowd.Add(SEntMan.SpawnEntity("Crowbar", new EntityCoordinates(grid.Owner, .5f, .5f)));
            SEntMan.SpawnEntity("WallSolid", new EntityCoordinates(grid.Owner, 1.5f, .5f));

            var reusable = new HashSet<EntityUid>();
            const LookupFlags flags = LookupFlags.Dynamic | LookupFlags.Static;
            foreach (var x in new[] { 0, -1, 0, 1, 2, 0, -1, 2, 1, 0 })
            {
                var tile = _map.GetTileRef(grid.Owner, grid.Comp, new Vector2i(x, 0));
                var original = _lookup.GetLocalEntitiesIntersecting(tile, flags: flags).ToArray();
                reusable.Clear();
                _lookup.GetLocalEntitiesIntersecting(tile.GridUid, tile.GridIndices, reusable, flags: flags);
                Assert.That(reusable.ToArray(), Is.EqualTo(original));
                // Independently ensure this actually covers collisions and a previous dense hit list.
                foreach (var id in crowd)
                    Assert.That(reusable.Contains(id), Is.EqualTo(x == 0));
            }
        });
    }
}
