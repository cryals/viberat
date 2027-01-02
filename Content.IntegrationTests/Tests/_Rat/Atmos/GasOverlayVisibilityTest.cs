using Content.IntegrationTests.Fixtures.Attributes;
using Content.Shared.Atmos.EntitySystems;
using Robust.Shared;
using Robust.Shared.GameObjects;
using ServerOverlay = Content.Server.Atmos.EntitySystems.GasTileOverlaySystem;

namespace Content.IntegrationTests.Tests.Atmos;

public sealed partial class SharedGasTileOverlayTest
{
    [Test]
    public async Task GasOverlaySendsChangesWhenViewerLeavesAndReturns()
    {
        var (coords, tile, mixture, _) = await PrepareGasTileTest();
        await InjectHotPlasma(ProcessEnt, tile, mixture, 400f);

        var grid = SEntMan.GetNetEntity(ProcessEnt);
        var index = SharedGasTileOverlaySystem.GetGasChunkIndices(tile);
        var net = Client.ResolveDependency<IEntityNetworkManager>();
        var overlay = SEntMan.System<ServerOverlay>();
        var session = ServerSession!;
        var previous = session.AttachedEntity;
        var added = 0;
        var removed = 0;
        var empty = 0;

        void Observe(object sender, object message)
        {
            if (message is not SharedGasTileOverlaySystem.GasOverlayUpdateEvent update)
                return;

            if (update.UpdatedChunks.TryGetValue(grid, out var chunks))
            {
                if (chunks.Count == 0)
                    empty++;
                else if (chunks.Exists(chunk => chunk.Index == index))
                    added++;
            }

            if (update.RemovedChunks.TryGetValue(grid, out var indices) && indices.Contains(index))
                removed++;
        }

        await OverrideCVar(Side.Server, CVars.NetPVS, true);
        await Client.WaitPost(() => net.ReceivedSystemMessage += Observe);
        try
        {
            await Server.WaitPost(() =>
            {
                var viewer = SSpawnAtPosition(null, coords);
                Server.PlayerMan.SetAttachedEntity(session, viewer);
                overlay.UpdateSessions();
                overlay.UpdateSessions(); // Same tick, same viewer, no invalidations.
                Server.PlayerMan.SetAttachedEntity(session, null);
                overlay.UpdateSessions();
                Server.PlayerMan.SetAttachedEntity(session, viewer);
                overlay.UpdateSessions();
            });
            await RunUntilSynced();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(added, Is.GreaterThanOrEqualTo(2), "Initial view and re-entry both need the chunk.");
                Assert.That(removed, Is.Positive, "The client needs to drop the chunk on exit.");
                Assert.That(empty, Is.Zero, "A stationary viewer must not receive empty grid updates.");
            }
        }
        finally
        {
            await Client.WaitPost(() => net.ReceivedSystemMessage -= Observe);
            await Server.WaitPost(() => Server.PlayerMan.SetAttachedEntity(session, previous));
        }
    }
}
