using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests.Atmos;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Reactions;

namespace Content.IntegrationTests.Tests._Rat.Atmos;

[TestFixture]
public sealed class GasReactionSelectionTest : AtmosTest
{
    [Test]
    [RunOnSide(Side.Server)]
    public void MatchesInitialEnergyAndTemperatureReference()
    {
        foreach (var temperature in new[] { 23.15f, 73.15f, 293.15f, 323.149f, 373.149f, 850f, 1300f })
        {
            foreach (var t in new[] { MathF.BitDecrement(temperature), temperature, MathF.BitIncrement(temperature) })
            {
                foreach (var concentration in new[] { 0f, MathF.BitDecrement(.01f), .01f, MathF.BitIncrement(.01f), 5f })
                {
                    var initial = new GasMixture(2500f) { Temperature = t };
                    initial.SetMoles(Gas.Nitrogen, 60f);
                    initial.SetMoles(Gas.Oxygen, 22f);
                    initial.SetMoles(Gas.Plasma, concentration);
                    initial.SetMoles(Gas.Tritium, concentration);
                    initial.SetMoles(Gas.Ammonia, concentration);
                    initial.SetMoles(Gas.NitrousOxide, concentration);
                    initial.SetMoles(Gas.Frezon, concentration);
                    AssertMixtureMatches(initial);
                }
            }
        }

        AssertMixtureMatches(GasMixture.SpaceGas);
    }

    private void AssertMixtureMatches(GasMixture initial)
    {
        var expected = new GasMixture(initial);
        var actual = new GasMixture(initial);
        if (initial.Immutable)
        {
            expected.MarkImmutable();
            actual.MarkImmutable();
        }

        // A nonzero sentinel also distinguishes an effect clearing its result from no effect.
        expected.ReactionResults[0] = actual.ReactionResults[0] = 4f;
        var initialTemperature = expected.Temperature;
        var initialEnergy = SAtmos.GetThermalEnergy(expected);
        var expectedResult = ReactionResult.NoReaction;
        foreach (var prototype in SAtmos.GasReactions)
        {
            if (initialEnergy < prototype.MinimumEnergyRequirement ||
                initialTemperature < prototype.MinimumTemperatureRequirement ||
                initialTemperature > prototype.MaximumTemperatureRequirement)
                continue;

            var satisfied = true;
            for (var i = 0; i < Atmospherics.TotalNumberOfGases; i++)
            {
                if (expected.GetMoles(i) < prototype.MinimumRequirements[i])
                {
                    satisfied = false;
                    break;
                }
            }

            if (!satisfied)
                continue;

            expectedResult = prototype.React(expected, null, SAtmos, SAtmos.HeatScale);
            if (expectedResult.HasFlag(ReactionResult.StopReactions))
                break;
        }

        var actualResult = SAtmos.React(actual, null);
        Assert.That(actualResult, Is.EqualTo(expectedResult));
        Assert.That(BitConverter.SingleToInt32Bits(actual.Temperature),
            Is.EqualTo(BitConverter.SingleToInt32Bits(expected.Temperature)));
        for (var i = 0; i < Atmospherics.AdjustedNumberOfGases; i++)
            Assert.That(BitConverter.SingleToInt32Bits(actual.GetMoles(i)), Is.EqualTo(BitConverter.SingleToInt32Bits(expected.GetMoles(i))), $"Gas {i}");
        for (var i = 0; i < expected.ReactionResults.Length; i++)
            Assert.That(BitConverter.SingleToInt32Bits(actual.ReactionResults[i]), Is.EqualTo(BitConverter.SingleToInt32Bits(expected.ReactionResults[i])), $"Reaction {i}");
    }
}
