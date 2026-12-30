#nullable enable
using System.Reflection;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests.Atmos;
using Content.Shared.Atmos;

namespace Content.IntegrationTests.Tests._Rat.Atmos;

[TestFixture]
public sealed class GasMalformedInputOrderingTest : AtmosTest
{
    [Test]
    [RunOnSide(Side.Server)]
    public void MutableMalformedMolesFailInOriginalEnergyCalculation()
    {
        // Test-owned mixtures only; create invalid shapes that public constructors deliberately reject.
        var field = typeof(GasMixture).GetField("Moles", BindingFlags.Public | BindingFlags.Instance)!;
        foreach (var moles in new float[]?[] { null, [], [1f], new float[Atmospherics.AdjustedNumberOfGases + 1] })
        {
            var mixture = new GasMixture(2500f) { Temperature = 293.15f };
            field.SetValue(mixture, moles);

            var expected = Assert.Catch(() => { _ = SAtmos.GetThermalEnergy(mixture); });
            var actual = Assert.Catch(() => { _ = SAtmos.React(mixture, null); });
            Assert.That(actual!.GetType(), Is.EqualTo(expected!.GetType()));
            Assert.That(actual.Message, Is.EqualTo(expected.Message));
        }
    }
}
