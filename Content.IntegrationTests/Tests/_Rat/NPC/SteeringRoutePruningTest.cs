using System.Collections.Generic;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.NPC.Pathfinding;
using Content.Server.NPC.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Rat.NPC;

[TestFixture]
public sealed class SteeringRoutePruningTest : GameTest
{
    [SidedDependency(Side.Server)] private NPCSteeringSystem _steering = default!;
    [SidedDependency(Side.Server)] private SharedTransformSystem _xform = default!;

    /// <summary>
    /// Ensures pruning a stale route prefix preserves the identity and order of all remaining polygons.
    /// </summary>
    [Test]
    public async Task CollinearRemainingNodesAreNotSimplified()
    {
        var map = await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var grid = map.Grid.Owner;
            var original = new List<PathPoly>();
            for (byte i = 0; i < 7; i++)
                original.Add(new PathPoly(grid, Vector2i.Zero, i, new Box2(i, 0, i + 1, 1), default, []));

            // Inside the first polygon: drop precisely that prefix. Before all polygons:
            // no nodes are behind us or eligible for pruning. The returned list is not simplified.
            foreach (var inside in new[] { true, false })
            {
                var path = new List<PathPoly>(original);
                var coords = new EntityCoordinates(grid, inside ? .5f : -1f, .5f);
                _steering.PrunePath(grid, _xform.ToMapCoordinates(coords), Vector2.UnitX, path);

                var offset = inside ? 1 : 0;
                Assert.That(path.Count, Is.EqualTo(original.Count - offset));
                for (var i = 0; i < path.Count; i++)
                    Assert.That(path[i], Is.SameAs(original[i + offset]));
            }
        });
    }
}
