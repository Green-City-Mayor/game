#if UNITY_INCLUDE_TESTS && GREENCITY_FULL_TESTS
using System.Collections.Generic;
using Buildings;
using CityEventSystem;
using CityProject;
using NUnit.Framework;
using TaxSystem;
using UnityEngine;

// EditMode tests for small pure pieces of gameplay logic that don't need a scene.
// Run: scripts/run-tests.ps1 -Platform EditMode   (or Window > General > Test Runner in Unity)
public class GameplayMathTests
{
    // ---- TaxSystem.Tax ----

    [Test]
    public void Tax_Value_IsBaseRateTimesModifier()
    {
        var tax = new Tax(0.3f, 1f);
        Assert.AreEqual(0.3f, tax.TaxValue, 1e-6f);
        tax.UpdateTaxModifier(0.5f);
        Assert.AreEqual(0.15f, tax.TaxValue, 1e-6f);
        tax.UpdateBaseTaxRate(1f);
        Assert.AreEqual(0.5f, tax.TaxValue, 1e-6f);
    }

    // ---- TempModifier ----

    [Test]
    public void TempModifier_CopyConstructor_CopiesValues_AndHandlesNull()
    {
        var src = new TempModifier(0.5f, 3);
        var copy = new TempModifier(src);
        Assert.AreEqual(0.5f, copy.value);
        Assert.AreEqual(3, copy.time);

        var fromNull = new TempModifier((TempModifier)null);
        Assert.AreEqual(1f, fromNull.value);
        Assert.AreEqual(0, fromNull.time);
    }

    // ---- CityProjectSO / CityProjectInstance ----

    [Test]
    public void CityProjectSO_CalculateTimeRequired_RoundsUp()
    {
        var so = ScriptableObject.CreateInstance<BuildingProjectSO>();
        so.Init("Test", "desc", turns: 5, cost: 100, costPerTurn: 10);
        Assert.AreEqual(5, so.TurnsRequired);
        Assert.AreEqual(100, so.Cost);
        Assert.AreEqual(10, so.CostPerTurn);
        Assert.AreEqual(5, so.CalculateTimeRequired(1f));
        Assert.AreEqual(3, so.CalculateTimeRequired(2f));   // ceil(5/2)
        Assert.AreEqual(4, so.CalculateTimeRequired(1.5f)); // ceil(3.33)
        Object.DestroyImmediate(so);
    }

    [Test]
    public void CityProjectInstance_ProgressAccounting()
    {
        var so = ScriptableObject.CreateInstance<BuildingProjectSO>();
        so.Init("Test", turns: 4);
        var instance = new CityProjectInstance(so);

        Assert.IsFalse(instance.IsCompleted());
        Assert.AreEqual(4, instance.TurnsRemaining());
        Assert.AreEqual(0f, instance.CompletionRate());

        // Tick partway only: completing would touch CityResources.Instance, which needs a scene.
        instance.Tick(1f);
        Assert.AreEqual(1f, instance.TimeActive);
        Assert.AreEqual(3, instance.TurnsRemaining());
        Assert.AreEqual(2, instance.TurnsRemaining(2f)); // ceil(3/2)
        Assert.AreEqual(0.25f, instance.CompletionRate(), 1e-6f);
        Assert.IsFalse(instance.IsCompleted());
        Object.DestroyImmediate(so);
    }

    [Test]
    public void CityProjectInstance_Summary_BeforeCompletion_OnlyShowsPerTurnCost()
    {
        var so = ScriptableObject.CreateInstance<BuildingProjectSO>();
        so.Init("Test", turns: 4, costPerTurn: 25);
        so.UpdateYields(new Dictionary<ResourceType, int> { { ResourceType.CO2, -10 } });
        var instance = new CityProjectInstance(so);

        var summary = instance.Summary();
        Assert.AreEqual(1, summary.Count);
        Assert.AreEqual(-25f, summary[ResourceType.Money]);
        Assert.AreEqual(0f, instance.GetYield(ResourceType.CO2)); // yields only count once completed
        Object.DestroyImmediate(so);
    }

    // ---- CityEventSystem probability math ----

    [Test]
    public void CityEventSelector_NormalizeValue_MapsRangeToMinusOneOne_AndClamps()
    {
        var go = new GameObject("selector");
        try
        {
            var selector = go.AddComponent<CityEventSelector>();
            Assert.AreEqual(-1f, selector.NormalizeValue(0f, 0f, 100f), 1e-6f);
            Assert.AreEqual(0f, selector.NormalizeValue(50f, 0f, 100f), 1e-6f);
            Assert.AreEqual(1f, selector.NormalizeValue(100f, 0f, 100f), 1e-6f);
            Assert.AreEqual(1f, selector.NormalizeValue(500f, 0f, 100f), 1e-6f);  // clamped
            Assert.AreEqual(-1f, selector.NormalizeValue(-50f, 0f, 100f), 1e-6f); // clamped
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void EventWithProbability_UsesConstantOverride_WhenSet()
    {
        var so = ScriptableObject.CreateInstance<CityEventSO>();
        so.eventWeights = new EventWeights(0.42f);
        var e = new EventWithPropability(so);
        Assert.AreEqual(0.42f, e.Probability, 1e-6f);
        e.UpdateProbability(new List<float> { 1f, 1f, 1f, 1f });
        Assert.AreEqual(0.42f, e.Probability, 1e-6f); // unchanged
        Object.DestroyImmediate(so);
    }

    [Test]
    public void EventWithProbability_WeightedProbability_IsNormalizedToZeroOne()
    {
        var so = ScriptableObject.CreateInstance<CityEventSO>();
        // Only CO2 matters, positively: high CO2 -> probability 1, low CO2 -> 0.
        so.eventWeights = new EventWeights(co2: 1f, awareness: 0f, resHap: 0f, busHap: 0f);
        var e = new EventWithPropability(so);

        e.UpdateProbability(new List<float> { 1f, 0f, 0f, 0f });
        Assert.AreEqual(1f, e.Probability, 1e-6f);

        e.UpdateProbability(new List<float> { -1f, 0f, 0f, 0f });
        Assert.AreEqual(0f, e.Probability, 1e-6f);

        e.UpdateProbability(new List<float> { 0f, 0f, 0f, 0f });
        Assert.AreEqual(0.5f, e.Probability, 1e-6f);
        Object.DestroyImmediate(so);
    }
}
#endif
