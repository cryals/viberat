using System.Threading;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.NPC.Pathfinding;
using Content.Shared.CCVar;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Rat.NPC;

[TestFixture]
public sealed class CompletedPathRequestTest : GameTest
{
    [SidedDependency(Side.Server)] private readonly SharedMapSystem _map = default!;
    [SidedDependency(Side.Server)] private readonly PathfindingSystem _pathfinding = default!;

    /// <summary>
    /// Ensures A* returns the seven corridor polygons in order and reports a missing destination as unreachable.
    /// </summary>
    [Test]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.PathfindingEnabled), true)]
    public async Task AStarReturnsExactlyTheSingleFloorCorridorInOrder()
    {
        var map = await CreateTestMap();
        var grid = map.Grid;
        EntityCoordinates Center(int x) => new(grid.Owner, x + .5f, .5f);
        await Server.WaitPost(() =>
        {
            for (var x = 0; x <= 6; x++)
                _map.SetTile(grid, new Vector2i(x, 0), map.Tile.Tile);
        });
        await RunSeconds(1.5f);

        Task<PathResultEvent> found = null!;
        Task<PathResultEvent> missing = null!;
        await Server.WaitPost(() =>
        {
            found = _pathfinding.GetPath(Center(0), Center(6), 0f, 0, 0, CancellationToken.None);
            missing = _pathfinding.GetPath(Center(0), Center(32), 0f, 0, 0, CancellationToken.None);
        });

        // Enqueue on the game thread, then step it. Do not await its own outstanding request there.
        for (var i = 0; i < 32 && !(found.IsCompleted && missing.IsCompleted); i++)
            await RunTicksSync(2);
        Assert.That(found.IsCompleted, Is.True, "Server did not complete the walkable route");
        Assert.That(missing.IsCompleted, Is.True, "Server did not complete the missing-target request");
        var good = await found;
        var bad = await missing;
        await Server.WaitAssertion(() =>
        {
            Assert.That(good.Result, Is.EqualTo(PathResult.Path));
            Assert.That(good.Path.Count, Is.EqualTo(7));
            for (var i = 0; i < good.Path.Count; i++)
            {
                Assert.That(good.Path[i], Is.SameAs(_pathfinding.GetPoly(Center(i))));
                Assert.That(good.Path[i].IsValid(), Is.True);
            }
            Assert.That(bad.Result, Is.EqualTo(PathResult.NoPath));
            Assert.That(bad.Path, Is.Empty);
        });
    }
}
