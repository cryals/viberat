using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.NPC.Pathfinding;
using Content.Shared.NPC;
using Content.Shared.CCVar;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Rat.NPC;

[TestFixture]
public sealed class NavmeshTileIsolationTest : GameTest
{
    [SidedDependency(Side.Server)] private SharedMapSystem _map = default!;
    [SidedDependency(Side.Server)] private PathfindingSystem _pathfinding = default!;

    [Test]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.PathfindingEnabled), true)]
    public async Task WallAndOpenTilesHaveDistinctPolygons()
    {
        var map = await CreateTestMap();
        var grid = map.Grid;
        var left = new EntityCoordinates(grid.Owner, -.5f, .5f);
        var wall = new EntityCoordinates(grid.Owner, .5f, .5f);
        var right = new EntityCoordinates(grid.Owner, 1.5f, .5f);
        await Server.WaitPost(() =>
        {
            _map.SetTile(grid, new Vector2i(-1, 0), map.Tile.Tile);
            _map.SetTile(grid, new Vector2i(1, 0), map.Tile.Tile);
            SEntMan.SpawnEntity("WallSolid", wall);
        });

        // Grid dirties are coalesced with a 0.45s cooldown. Advance simulation, not wall time.
        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            var obstacle = _pathfinding.GetPoly(wall);
            Assert.That(obstacle, Is.Not.Null);
            Assert.That(obstacle!.Data.CollisionLayer | obstacle.Data.CollisionMask, Is.Not.Zero);

            foreach (var free in new[] { left, right })
            {
                var poly = _pathfinding.GetPoly(free);
                Assert.That(poly, Is.Not.Null);
                Assert.That(poly!.Data.CollisionLayer | poly.Data.CollisionMask, Is.Zero);
                Assert.That(poly.Data.Flags & PathfindingBreadcrumbFlag.Space, Is.EqualTo(PathfindingBreadcrumbFlag.None));
            }
        });
    }
}
