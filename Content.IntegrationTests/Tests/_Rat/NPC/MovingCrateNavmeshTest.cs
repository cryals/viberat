using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.NPC.Pathfinding;
using Content.Shared.CCVar;
using Content.Shared.NPC;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Rat.NPC;

[TestFixture]
public sealed class MovingCrateNavmeshTest : GameTest
{
    [SidedDependency(Side.Server)] private readonly SharedMapSystem _map = default!;
    [SidedDependency(Side.Server)] private readonly SharedTransformSystem _transform = default!;
    [SidedDependency(Side.Server)] private readonly EntityLookupSystem _lookup = default!;
    [SidedDependency(Side.Server)] private readonly IGameTiming _timing = default!;

    [Test]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.PathfindingEnabled), true)]
    public async Task MovementDirtiesOriginalCornerOrderAndSchedulesOnce()
    {
        var map = await CreateTestMap();
        var grid = map.Grid;
        EntityUid crate = default;
        await Server.WaitPost(() =>
        {
            for (var x = -2; x <= 10; x++)
            for (var y = -2; y <= 2; y++)
                _map.SetTile(grid, new Vector2i(x, y), map.Tile.Tile);

            crate = SEntMan.SpawnEntity("CrateGenericSteel", new EntityCoordinates(grid.Owner, 1.5f, 1.5f));
        });

        // Drain spawn/tile dirties and leave the last navmesh deadline in the past.
        await RunSeconds(1.5f);
        await Server.WaitAssertion(() =>
        {
            var comp = SComp<GridPathfindingComponent>(grid.Owner);
            var xform = SComp<TransformComponent>(crate);
            Assert.That(xform.ParentUid, Is.EqualTo(grid.Owner));
            Assert.That(comp.DirtyChunks, Is.Empty, "Fixture must start after its initial grid rebuild");
            var expected = new HashSet<Vector2i>();
            var now = _timing.CurTime;
            Assert.That(comp.NextUpdate, Is.LessThan(now));
            var deadline = now + TimeSpan.FromSeconds(.45);

            foreach (var (position, cornerCount) in new (Vector2, int)[]
            {
                (new(0, 0), 4),       // all four at once, including negative coordinates
                (new(8, 1.5f), 2),    // X boundary
                (new(9.5f, 0), 2),    // Y boundary
                (new(9.5f, 1.5f), 1), // completely inside an already-dirty chunk
                (new(.125f, 0), 4),   // four duplicate insertions at a different position
            })
            {
                var aabb = _lookup.GetAABBNoContainer(crate, position, xform.LocalRotation);
                var fromThisMove = new HashSet<Vector2i>();
                foreach (var corner in new[] { aabb.BottomLeft, aabb.TopRight, aabb.BottomRight, aabb.TopLeft })
                {
                    var key = new Vector2i((int) Math.Floor(corner.X / SharedPathfindingSystem.ChunkSize),
                        (int) Math.Floor(corner.Y / SharedPathfindingSystem.ChunkSize));
                    fromThisMove.Add(key);
                    expected.Add(key);
                }
                Assert.That(fromThisMove.Count, Is.EqualTo(cornerCount), "Test crate did not straddle the intended boundary");

                // Public transform API broadcasts the same MoveEvent an ordinary ingame move would.
                _transform.SetCoordinates(crate, new EntityCoordinates(grid.Owner, position));
                Assert.That(xform.ParentUid, Is.EqualTo(grid.Owner));
                Assert.That(comp.DirtyChunks.ToArray(), Is.EqualTo(expected.ToArray()));
                Assert.That(comp.NextUpdate, Is.EqualTo(deadline));
            }
        });
    }
}
