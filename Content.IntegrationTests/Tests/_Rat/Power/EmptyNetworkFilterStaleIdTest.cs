using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.Power.Pow3r;
using Robust.Shared;
using Robust.Shared.Threading;
using Serilog.Events;
using static Content.Server.Power.Pow3r.PowerState;

namespace Content.IntegrationTests.Tests._Rat.Power;

[TestFixture, NonParallelizable]
public sealed class EmptyNetworkFilterStaleIdTest : GameTest
{
    [SidedDependency(Side.Server)] private readonly IParallelManager _parallel = default!;

    [Test]
    [RunOnSide(Side.Server)]
    [EnsureCVar(Side.Server, typeof(CVars), nameof(CVars.ThreadParallelCount), 4)]
    public void ActualParallelManagerSkipsTheSameMembersAfterStaleLoadId()
    {
        Assert.That(_parallel.ParallelProcessCount, Is.GreaterThan(1));
        var baseline = Prepare();
        var candidate = Prepare();
        var observed = 0;
        var candidateSolver = new BatteryRampPegSolver(false, true);

        // The two deliberately stale IDs must log exactly two specific engine
        // scheduler errors. Every other error remains a failing test log.
        bool Judge(string source, LogEvent log)
        {
            if (source != "parallel" || log.Level != LogEventLevel.Error)
                return false;

            var text = log.RenderMessage();
            if (!text.StartsWith("Exception in ParallelManager: System.Collections.Generic.KeyNotFoundException",
                    StringComparison.Ordinal) || !text.Contains("BatteryRampPegSolver.UpdateNetwork", StringComparison.Ordinal))
                return false;

            return Interlocked.Increment(ref observed) <= 2;
        }

        Assert.That(Pair.ServerLogHandler.FailingLogs, Is.Empty);
        Pair.ServerLogHandler.JudgeLog += Judge;
        try
        {
            new BatteryRampPegSolver().Tick(.1f, baseline, _parallel);
            Assert.That(observed, Is.EqualTo(1));
            candidateSolver.Tick(.1f, candidate, _parallel);
            Assert.That(observed, Is.EqualTo(2));
        }
        finally
        {
            Pair.ServerLogHandler.JudgeLog -= Judge;
        }

        EmptyNetworkFilterTest.AssertEqual(baseline, candidate);
        // Assert this stale-ID test actually reached the compacted scheduler
        // path, rather than passing only because the stricter probe fell back.
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var retained = typeof(BatteryRampPegSolver).GetField("_retainedNetworks", flags)!
            .GetValue(candidateSolver) as List<Network>;
        var job = typeof(BatteryRampPegSolver).GetField("_networkJob", flags)!.GetValue(candidateSolver)!;
        Assert.That(retained, Is.Not.Null);
        Assert.That(retained!.Capacity, Is.GreaterThan(0));
        Assert.That(retained, Is.Empty);
        Assert.That(job.GetType().GetField("Networks")!.GetValue(job), Is.SameAs(retained));

        var nets = candidate.Networks.Values.ToArray();
        // 16..19 is one original 4-network callback: 16 runs, 17 throws,
        // 18 (a valid load) and 19 (structurally empty) must BOTH remain
        // untouched. The different callback starting at 20 still runs.
        Assert.That(nets[16].LastCombinedLoad, Is.GreaterThan(0));
        Assert.That(BitConverter.SingleToInt32Bits(nets[17].LastCombinedLoad), Is.EqualTo(int.MinValue));
        Assert.That(BitConverter.SingleToInt32Bits(nets[18].LastCombinedLoad), Is.EqualTo(int.MinValue));
        Assert.That(BitConverter.SingleToInt32Bits(nets[19].LastCombinedLoad), Is.EqualTo(int.MinValue));
        Assert.That(nets[20].LastCombinedLoad, Is.GreaterThan(0));
    }

    private static PowerState Prepare()
    {
        var state = EmptyNetworkFilterTest.CreateState(512, 20, linkedBattery: false);
        var nets = state.Networks.Values.ToArray();

        // Simulate a genuinely freed generational ID still present in the
        // network membership. Unlike a null-list case, this remains a valid
        // structurally nonempty network through depth validation.
        var stale = new Load { DesiredPower = 70f, LinkedNetwork = nets[17].Id };
        state.Loads.Allocate(out var staleId) = stale;
        stale.Id = staleId;
        nets[17].Loads.Add(staleId);
        state.Loads.Free(staleId);

        AddValidLoad(nets[16]);
        AddValidLoad(nets[18]);
        AddValidLoad(nets[20]);
        return state;

        void AddValidLoad(Network network)
        {
            var load = new Load { DesiredPower = 256f, LinkedNetwork = network.Id };
            state.Loads.Allocate(out var id) = load;
            load.Id = id;
            network.Loads.Add(id);
        }
    }
}
