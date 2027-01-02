using Content.Shared.Body.Components;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.Reagent;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Chemistry;

public sealed partial class SolutionSystemTests
{
    [TestPrototypes]
    private const string MetabolizerProbe = """
        - type: entity
          id: RatMetabolismEligibilityProbe
          parent: SolutionTarget
          components:
          - type: Bloodstream
            bloodlossDamage: { types: { Bloodloss: 1 } }
            bloodlossHealDamage: { types: { Bloodloss: -1 } }
          - type: Metabolizer
            updateInterval: 0
            stages: [Bloodstream]
            solutions:
              Bloodstream:
                solutionName: beaker
                solutionOnBody: false
        """;

    [Test]
    public async Task MetabolismPreservesExcludedReagentAndConsumesEligibleReagent()
    {
        await CreateTestMap();
        Entity<SolutionComponent> source = default;
        Solution contents = default;
        ReagentId blood = default;
        await Server.WaitAssertion(() =>
        {
            var owner = SSpawnAtPosition("RatMetabolismEligibilityProbe", TestMap.GridCoords);
            Assert.That(_solutionContainer.TryGetSolution(owner, "beaker", out var solution, out contents));
            source = solution.Value;
            Assert.That(_solutionContainer.TryGetSolution(owner, BloodstreamComponent.DefaultBloodSolutionName, out _, out var bloodstream));
            blood = bloodstream.Contents[0].Reagent; // Blood exclusion includes the donor's reagent data.
            Assert.That(_solutionContainer.TryAddReagent(source, blood, 5, out _));
        });

        await Server.WaitRunTicks(1);
        await Server.WaitAssertion(() =>
        {
            Assert.That(contents.GetTotalPrototypeQuantity("Blood").Float(), Is.EqualTo(5f));
            Assert.That(_solutionContainer.TryAddReagent(source, TestReagentA, 4, out _));
        });

        await Server.WaitRunTicks(1);
        await Server.WaitAssertion(() =>
        {
            Assert.That(contents.GetTotalPrototypeQuantity("Blood").Float(), Is.EqualTo(5f));
            Assert.That(contents.GetTotalPrototypeQuantity(TestReagentA).Float(), Is.EqualTo(3f));
            _solutionContainer.RemoveReagent(source, blood, 5);
        });

        await Server.WaitRunTicks(1);
        await Server.WaitAssertion(() =>
            Assert.That(contents.GetTotalPrototypeQuantity(TestReagentA).Float(), Is.EqualTo(2f)));
    }
}
