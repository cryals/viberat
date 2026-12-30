using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.Power.Pow3r;
using Robust.Shared;
using Robust.Shared.Threading;

namespace Content.IntegrationTests.Tests._Rat.Power;

[TestFixture, NonParallelizable]
public sealed class EmptyNetworkFilterParallelTest : GameTest
{
    [SidedDependency(Side.Server)] private readonly IParallelManager _parallel = default!;

    /// <summary>
    /// Compares the real parallel solver against the legacy path and verifies that the retained batches were scheduled.
    /// </summary>
    [Test]
    [RunOnSide(Side.Server)]
    [EnsureCVar(Side.Server, typeof(CVars), nameof(CVars.ThreadParallelCount), 4)]
    public void RealServerParallelSolverMatchesAndActuallyUsesCompactedBatches()
    {
        Assert.That(_parallel.ParallelProcessCount, Is.GreaterThan(1),
            "This test must exercise the actual multi-worker path");
        EmptyNetworkFilterTest.VerifyDifferential(_parallel);

        var state = EmptyNetworkFilterTest.CreateState(512, 20, linkedBattery: false);
        var baselineState = EmptyNetworkFilterTest.CreateState(512, 20, linkedBattery: false);
        var candidate = new BatteryRampPegSolver(false, true);
        candidate.Tick(.1f, state, _parallel);
        new BatteryRampPegSolver().Tick(.1f, baselineState, _parallel);
        EmptyNetworkFilterTest.AssertEqual(baselineState, state);

        // A single eligible layer: verify the blocking scheduler actually received
        // the retained scratch list (now empty after the successful join), not
        // merely that the selection helper would have filtered it.
        var scratch = candidate.FilterScratchState;
        Assert.That(scratch.RetainedCapacity, Is.GreaterThan(0));
        Assert.That(scratch.RetainedCount, Is.EqualTo(0));
        Assert.That(scratch.JobUsesRetained, Is.True);
        Assert.That(state.GroupedNets![0].Count, Is.EqualTo(512));
    }
}
