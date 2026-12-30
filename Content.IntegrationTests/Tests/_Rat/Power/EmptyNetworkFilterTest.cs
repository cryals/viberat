using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.Power.Pow3r;
using Robust.Shared;
using Robust.Shared.Threading;
using Robust.UnitTesting;
using static Content.Server.Power.Pow3r.PowerState;

namespace Content.IntegrationTests.Tests._Rat.Power;

[TestFixture]
public sealed class EmptyNetworkFilterTest
{
    private static readonly float NegativeZero = BitConverter.Int32BitsToSingle(int.MinValue);

    [TestCase(255, 0, false)]
    [TestCase(256, 0, true)]
    [TestCase(256, 2, false)] // Two retained batches would run serially.
    [TestCase(256, 3, true)]
    [TestCase(256, 16, true)] // Exactly 75% of the group can be omitted.
    [TestCase(256, 17, false)]
    [TestCase(257, 3, true)] // One-item partial final batch.
    [TestCase(259, 3, true)] // Three-item partial final batch.
    [TestCase(512, 28, true)]
    [TestCase(512, 35, false)]
    [TestCase(512, 512, false)]
    public void FilterPreservesOriginalBatchBoundaries(int size, int activeCount, bool expectedFilter)
    {
        var group = Enumerable.Range(0, size).Select(i => SeedNetwork()).ToList();
        var activeBatches = new HashSet<int>();
        for (var i = 0; i < activeCount; i++)
        {
            // The 75% boundary cases deliberately pass the preflight with
            // exactly eight nonempty sampled batches. The 17th retained
            // batch is unsampled, so the full scan must detect the excess.
            var index = size == 256 && (activeCount is 16 or 17)
                ? (i == 16 ? 17 : i) * 4
                : i * (size - 1) / Math.Max(1, activeCount - 1);
            var net = group[index];
            // Membership alone is sufficient, irrespective of voltage, demand,
            // paused state, disabled state, or whether the other lists are empty.
            var list = (i % 4) switch
            {
                0 => net.Loads,
                1 => net.Supplies,
                2 => net.BatteryLoads,
                _ => net.BatterySupplies,
            };
            list.Add(new NodeId(i, 1));
            activeBatches.Add(index / 4);
        }

        var original = group.ToArray();
        var expectedRetained = original.Where((_, i) => activeBatches.Contains(i / 4)).ToArray();
        var solver = new BatteryRampPegSolver(false, true);
        var selected = solver.PrepareNetworkGroup(group);

        Assert.That(group.ToArray(), Is.EqualTo(original));
        if (expectedFilter)
        {
            Assert.That(selected, Is.Not.SameAs(group));
            Assert.That(selected.Count, Is.EqualTo(expectedRetained.Length));
            for (var i = 0; i < selected.Count; i++)
            {
                Assert.That(selected[i], Is.SameAs(expectedRetained[i]));
                Assert.That(group.IndexOf(selected[i]) % 4, Is.EqualTo(i % 4));
            }

            for (var i = 0; i < group.Count; i++)
            {
                if (activeBatches.Contains(i / 4))
                    AssertStillSeeded(group[i]);
                else
                    AssertPositiveZeros(group[i]);
            }
        }
        else
        {
            Assert.That(selected, Is.SameAs(group));
            foreach (var net in group)
                AssertStillSeeded(net);
        }

        var defaultSolver = new BatteryRampPegSolver();
        Assert.That(defaultSolver.PrepareNetworkGroup(group), Is.SameAs(group));
        var serialSolver = new BatteryRampPegSolver(true, true);
        Assert.That(serialSolver.PrepareNetworkGroup(group), Is.SameAs(group));
    }

    [TestCase("dense")]
    [TestCase("near-half")]
    [TestCase("sample-nine")]
    [TestCase("adversarial-sparse")]
    [TestCase("sample-malformed")]
    public void RejectedPreflightLeavesScratchUnallocated(string profile)
    {
        const int size = 512;
        var group = Enumerable.Range(0, size).Select(_ => SeedNetwork()).ToList();
        if (profile == "dense")
        {
            foreach (var net in group)
                net.Loads.Add(new NodeId(0, 1));
        }
        else if (profile == "near-half")
        {
            // Half the callbacks are nonempty, distributed as one cluster.
            // This now rejects at the probe without copying half the group.
            for (var batch = 64; batch < 128; batch++)
                group[batch * 4].Loads.Add(new NodeId(batch, 1));
        }
        else if (profile == "sample-nine")
        {
            // Nine of the 32 sampled callbacks are nonempty, despite only
            // 36 of all 512 items being retained. The stricter sample gate
            // is intentionally rejection-only, with no state writes.
            for (var sample = 0; sample < 9; sample++)
                group[sample * 127 / 31 * 4].Supplies.Add(new NodeId(sample, 1));
        }
        else if (profile == "adversarial-sparse")
        {
            // Only 32 of 128 batches are nonempty, but every sampled batch
            // contains one member. A rejection is safe, not a missed update.
            for (var sample = 0; sample < 32; sample++)
                group[sample * 127 / 31 * 4].Supplies.Add(new NodeId(sample, 1));
        }
        else
        {
            group[0].Loads = null!;
        }

        var solver = new BatteryRampPegSolver(false, true);
        Assert.That(solver.PrepareNetworkGroup(group), Is.SameAs(group));
        Assert.That(Scratch(solver, "_retainedNetworks"), Is.Null);
        Assert.That(Scratch(solver, "_emptyBatchStarts"), Is.Null);
        foreach (var net in group)
            AssertStillSeeded(net);
    }

    [Test]
    public void PassingBiasedProbeDoesNotOverrideFullScanThreshold()
    {
        const int size = 512;
        var group = Enumerable.Range(0, size).Select(_ => SeedNetwork()).ToList();
        var sampled = Enumerable.Range(0, 32).Select(i => i * 127 / 31).ToHashSet();
        // Every sampled block is empty, but three quarters of the actual
        // callbacks are nonempty. The full scan must reject without writes.
        for (var i = 0; i < size / 4; i++)
        {
            if (!sampled.Contains(i))
                group[i * 4].Loads.Add(new NodeId(i, 1));
        }

        var solver = new BatteryRampPegSolver(false, true);
        Assert.That(solver.PrepareNetworkGroup(group), Is.SameAs(group));
        Assert.That(Scratch(solver, "_retainedNetworks"), Is.Not.Null);
        Assert.That((List<Network>) Scratch(solver, "_retainedNetworks")!, Is.Empty);
        Assert.That((List<int>) Scratch(solver, "_emptyBatchStarts")!, Is.Empty);
        foreach (var net in group)
            AssertStillSeeded(net);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ClusteredAndRandomSparseGroupsStillCompact(bool random)
    {
        const int size = 1024;
        const int activeCount = 64;
        var group = Enumerable.Range(0, size).Select(_ => SeedNetwork()).ToList();
        var indices = Enumerable.Range(0, size).ToArray();
        if (random)
        {
            var rng = new Random(20261230);
            for (var i = indices.Length - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                (indices[i], indices[j]) = (indices[j], indices[i]);
            }
        }

        var activeBatches = new HashSet<int>();
        foreach (var idx in indices.Take(activeCount))
        {
            group[idx].BatterySupplies.Add(new NodeId(idx, 1));
            activeBatches.Add(idx / 4);
        }

        var expected = group.Where((_, idx) => activeBatches.Contains(idx / 4)).ToArray();
        var solver = new BatteryRampPegSolver(false, true);
        var selected = solver.PrepareNetworkGroup(group);
        Assert.That(selected, Is.Not.SameAs(group));
        Assert.That(selected.ToArray(), Is.EqualTo(expected));
        for (var i = 0; i < group.Count; i++)
        {
            if (activeBatches.Contains(i / 4))
                AssertStillSeeded(group[i]);
            else
                AssertPositiveZeros(group[i]);
        }
    }

    private static object Scratch(BatteryRampPegSolver solver, string name)
        => typeof(BatteryRampPegSolver).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(solver);

    [Test]
    public void StaleIdCannotChangeTheRemainderOfItsOriginalSchedulerCallback()
    {
        var group = Enumerable.Range(0, 259).Select(i => SeedNetwork()).ToList();
        group[4].Supplies.Add(new NodeId(1, 1));
        group[13].Loads.Add(new NodeId(int.MaxValue, 32)); // stale/invalid active ID
        group[14].Loads.Add(new NodeId(2, 1)); // must still follow index 13 in same callback
        group[257].BatterySupplies.Add(new NodeId(3, 1));
        var solver = new BatteryRampPegSolver(false, true);
        var selected = solver.PrepareNetworkGroup(group);

        var expected = new[] { 4, 5, 6, 7, 12, 13, 14, 15, 256, 257, 258 };
        Assert.That(selected.Count, Is.EqualTo(expected.Length));
        for (var i = 0; i < selected.Count; i++)
        {
            Assert.That(selected[i], Is.SameAs(group[expected[i]]));
            Assert.That(expected[i] % 4, Is.EqualTo(i % 4));
            AssertStillSeeded(selected[i]);
        }

        Assert.That(selected[5], Is.SameAs(group[13]));
        Assert.That(selected[6], Is.SameAs(group[14]));
    }

    [Test]
    public void MalformedMembershipFallsBackBeforeWrites()
    {
        var group = Enumerable.Range(0, 512).Select(_ => SeedNetwork()).ToList();
        var solver = new BatteryRampPegSolver(false, true);
        // Includes a valid active prefix, a large structurally empty run, and
        // a malformed list later in the group. No partial reset on fallback.
        group[3].Loads.Add(new NodeId(2, 1));
        group[307].Loads = null!;
        Assert.That(solver.PrepareNetworkGroup(group), Is.SameAs(group));
        Assert.That((List<Network>) Scratch(solver, "_retainedNetworks")!, Is.Empty);
        Assert.That((List<int>) Scratch(solver, "_emptyBatchStarts")!, Is.Empty);
        foreach (var net in group)
            AssertStillSeeded(net);

        var legacyState = CreateState(512, 0);
        var candidateState = CreateState(512, 0);
        legacyState.Networks.Values.ElementAt(307).Loads = null!;
        candidateState.Networks.Values.ElementAt(307).Loads = null!;
        var parallel = new TestingParallelManager();
        Assert.Throws<NullReferenceException>(() => new BatteryRampPegSolver().Tick(.1f, legacyState, parallel));
        Assert.Throws<NullReferenceException>(() => solver.Tick(.1f, candidateState, parallel));
        AssertEqual(legacyState, candidateState);
    }

    [Test]
    public void OneWorkerSolverRetainsLegacyBehaviorAcrossLiveMembershipAndStateChanges()
    {
        var parallel = new TestingParallelManager();
        VerifyDifferential(parallel);
    }

    internal static void VerifyDifferential(IParallelManager parallel)
    {
        var legacy = new BatteryRampPegSolver();
        var candidate = new BatteryRampPegSolver(false, true);
        var left = CreateState(512, 20);
        var right = CreateState(512, 20);

        void Tick(float dt)
        {
            legacy.Tick(dt, left, parallel);
            candidate.Tick(dt, right, parallel);
            AssertEqual(left, right);
        }

        // Initial state includes nonempty supply-only, load-only,
        // paused/disabled nodes, linked battery, and empty networks.
        Tick(.1f);
        Tick(.03125f);

        var leftGroups = left.GroupedNets!;
        var rightGroups = right.GroupedNets!;
        var selectedIndex = 511;
        var leftNet = left.Networks.Values.ElementAt(selectedIndex);
        var rightNet = right.Networks.Values.ElementAt(selectedIndex);
        Assert.That(leftNet.Loads, Is.Empty);
        Assert.That(rightNet.Loads, Is.Empty);
        AssertPositiveZeros(leftNet);
        AssertPositiveZeros(rightNet);

        // Empty -> active without invalidating GroupedNets: load/supply-only
        // changes do not affect depth. Must be detected on this tick.
        AddLoad(left, leftNet, 128f);
        AddLoad(right, rightNet, 128f);
        AddSupply(left, leftNet, 1024f);
        AddSupply(right, rightNet, 1024f);
        Tick(.125f);
        Assert.That(left.GroupedNets, Is.SameAs(leftGroups));
        Assert.That(right.GroupedNets, Is.SameAs(rightGroups));
        Assert.That(rightNet.LastCombinedLoad, Is.GreaterThan(0));
        Assert.That(rightNet.LastCombinedSupply, Is.GreaterThan(0));

        // Pause, disable and re-enable, without changing four-list membership.
        left.Loads[leftNet.Loads[0]].Paused = true;
        right.Loads[rightNet.Loads[0]].Paused = true;
        left.Supplies[leftNet.Supplies[0]].Enabled = false;
        right.Supplies[rightNet.Supplies[0]].Enabled = false;
        Tick(.03125f);
        left.Loads[leftNet.Loads[0]].Paused = false;
        right.Loads[rightNet.Loads[0]].Paused = false;
        left.Supplies[leftNet.Supplies[0]].Enabled = true;
        right.Supplies[rightNet.Supplies[0]].Enabled = true;
        Tick(.25f);

        // Active -> empty without changing authoritative group objects.
        Empty(left, leftNet);
        Empty(right, rightNet);
        Tick(.03125f);
        AssertPositiveZeros(leftNet);
        AssertPositiveZeros(rightNet);
        Assert.That(right.GroupedNets, Is.SameAs(rightGroups));

        // Replacement in the same store reuses the index with a new generation
        // and a different network object. The next group rebuild must see it.
        left.Networks.Free(leftNet.Id);
        right.Networks.Free(rightNet.Id);
        var leftReplacement = AddNetwork(left);
        var rightReplacement = AddNetwork(right);
        Assert.That(rightReplacement, Is.Not.SameAs(rightNet));
        Assert.That(rightReplacement.Id.Index, Is.EqualTo(rightNet.Id.Index));
        Assert.That(rightReplacement.Id.Generation, Is.Not.EqualTo(rightNet.Id.Generation));
        left.GroupedNets = null;
        right.GroupedNets = null;
        AddSupply(left, leftReplacement, 351f);
        AddSupply(right, rightReplacement, 351f);
        Tick(.125f);
        Assert.That(rightReplacement.LastCombinedSupply, Is.GreaterThan(0));

        // Use the same solver instances on entirely different PowerState
        // objects. No cached references to the preceding state may survive.
        left = CreateState(768, 32);
        right = CreateState(768, 32);
        Tick(.1f);
        Tick(.0625f);
    }

    internal static PowerState CreateState(int count, int activeCount, bool linkedBattery = true)
    {
        var state = new PowerState();
        var nets = new Network[count];
        for (var i = 0; i < count; i++)
            nets[i] = AddNetwork(state);

        // Spread active networks across the group rather than clustering them.
        for (var i = 0; i < activeCount; i++)
        {
            var net = nets[i * count / activeCount];
            switch (i % 4)
            {
                case 0:
                    AddLoad(state, net, 37f + i);
                    AddSupply(state, net, 660f + i);
                    break;
                case 1:
                    AddSupply(state, net, 440f + i);
                    break;
                case 2:
                    AddLoad(state, net, 28f + i);
                    break;
                case 3:
                    AddLoad(state, net, 52f + i).Paused = true;
                    AddSupply(state, net, 730f + i).Enabled = false;
                    break;
            }
        }

        if (linkedBattery && activeCount >= 2)
        {
            // Different heights: output network (child) is solved before input
            // network, with real battery ramping, demand and storage state.
            var charging = nets[1];
            var discharging = nets[2];
            AddSupply(state, charging, 1200f);
            AddLoad(state, discharging, 140f);
            var battery = new Battery
            {
                Capacity = 50000f,
                CurrentStorage = 20000f,
                MaxChargeRate = 400f,
                MaxSupply = 900f,
                Efficiency = .875f,
                SupplyRampTolerance = 150f,
                SupplyRampRate = 100f,
                LinkedNetworkCharging = charging.Id,
                LinkedNetworkDischarging = discharging.Id,
            };
            state.Batteries.Allocate(out var batteryId) = battery;
            battery.Id = batteryId;
            charging.BatteryLoads.Add(batteryId);
            discharging.BatterySupplies.Add(batteryId);
        }

        return state;
    }

    private static Network SeedNetwork()
        => new()
        {
            LastCombinedLoad = NegativeZero,
            LastCombinedSupply = 321f,
            LastCombinedMaxSupply = BitConverter.Int32BitsToSingle(unchecked((int) 0x7FC01234)),
        };

    private static Network AddNetwork(PowerState state)
    {
        var network = SeedNetwork();
        state.Networks.Allocate(out var id) = network;
        network.Id = id;
        return network;
    }

    private static Load AddLoad(PowerState state, Network net, float demand)
    {
        var load = new Load { DesiredPower = demand, ReceivingPower = 13f, LinkedNetwork = net.Id };
        state.Loads.Allocate(out var id) = load;
        load.Id = id;
        net.Loads.Add(id);
        return load;
    }

    private static Supply AddSupply(PowerState state, Network net, float max)
    {
        var supply = new Supply
        {
            MaxSupply = max,
            SupplyRampRate = 85f,
            SupplyRampTolerance = 111f,
            SupplyRampPosition = 15f,
            CurrentSupply = 9f,
            AvailableSupply = 12f,
            LinkedNetwork = net.Id,
        };
        state.Supplies.Allocate(out var id) = supply;
        supply.Id = id;
        net.Supplies.Add(id);
        return supply;
    }

    private static void Empty(PowerState state, Network network)
    {
        foreach (var id in network.Loads)
            state.Loads.Free(id);
        foreach (var id in network.Supplies)
            state.Supplies.Free(id);
        network.Loads.Clear();
        network.Supplies.Clear();
    }

    private static void AssertStillSeeded(Network net)
    {
        Assert.That(BitConverter.SingleToInt32Bits(net.LastCombinedLoad), Is.EqualTo(int.MinValue));
        Assert.That(net.LastCombinedSupply, Is.EqualTo(321f));
        Assert.That(BitConverter.SingleToInt32Bits(net.LastCombinedMaxSupply),
            Is.EqualTo(unchecked((int) 0x7FC01234)));
    }

    private static void AssertPositiveZeros(Network net)
    {
        Assert.That(BitConverter.SingleToInt32Bits(net.LastCombinedLoad), Is.Zero);
        Assert.That(BitConverter.SingleToInt32Bits(net.LastCombinedSupply), Is.Zero);
        Assert.That(BitConverter.SingleToInt32Bits(net.LastCombinedMaxSupply), Is.Zero);
    }

    internal static void AssertEqual(PowerState left, PowerState right)
    {
        AssertStore(left.Networks.Values, right.Networks.Values);
        AssertStore(left.Loads.Values, right.Loads.Values);
        AssertStore(left.Supplies.Values, right.Supplies.Values);
        AssertStore(left.Batteries.Values, right.Batteries.Values);

        Assert.That(right.GroupedNets!.Count, Is.EqualTo(left.GroupedNets!.Count));
        for (var i = 0; i < left.GroupedNets.Count; i++)
        {
            Assert.That(right.GroupedNets[i].Select(n => n.Id).ToArray(),
                Is.EqualTo(left.GroupedNets[i].Select(n => n.Id).ToArray()));
            foreach (var net in right.GroupedNets[i])
                Assert.That(net, Is.SameAs(right.Networks[net.Id]));
        }
    }

    private static void AssertStore<T>(IEnumerable<T> left, IEnumerable<T> right) where T : class
    {
        var a = left.ToArray();
        var b = right.ToArray();
        Assert.That(b.Length, Is.EqualTo(a.Length));
        // Compare all public fields, including JsonIgnore runtime fields, not
        // serialized state or tolerance-based floating point approximations.
        var fields = typeof(T).GetFields(BindingFlags.Instance | BindingFlags.Public);
        for (var i = 0; i < a.Length; i++)
        foreach (var field in fields)
        {
            var x = field.GetValue(a[i]);
            var y = field.GetValue(b[i]);
            var message = $"{typeof(T).Name}[{i}].{field.Name}";
            if (x is float xf)
                Assert.That(BitConverter.SingleToInt32Bits((float)y!), Is.EqualTo(BitConverter.SingleToInt32Bits(xf)), message);
            else if (x is List<NodeId> ids)
                Assert.That((List<NodeId>)y!, Is.EqualTo(ids), message);
            else
                Assert.That(y, Is.EqualTo(x), message);
        }
    }
}

[TestFixture, NonParallelizable]
public sealed class EmptyNetworkFilterParallelTest : GameTest
{
    [SidedDependency(Side.Server)] private readonly IParallelManager _parallel = default!;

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
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var retained = typeof(BatteryRampPegSolver).GetField("_retainedNetworks", flags)!
            .GetValue(candidate) as List<Network>;
        var job = typeof(BatteryRampPegSolver).GetField("_networkJob", flags)!.GetValue(candidate)!;
        var jobNetworks = job.GetType().GetField("Networks")!.GetValue(job);
        Assert.That(retained, Is.Not.Null);
        Assert.That(retained!.Capacity, Is.GreaterThan(0));
        Assert.That(retained, Is.Empty);
        Assert.That(jobNetworks, Is.SameAs(retained));
        Assert.That(state.GroupedNets![0].Count, Is.EqualTo(512));
    }
}
