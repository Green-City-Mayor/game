#if UNITY_INCLUDE_TESTS && GREENCITY_FULL_TESTS
using NUnit.Framework;

// EditMode tests for the pure-C# resource math in Assets/_/Scripts/Resources/ResourceManager.cs.
// Run: scripts/run-tests.ps1 -Platform EditMode   (or Window > General > Test Runner in Unity)
public class ResourceManagerTests
{
    [Test]
    public void GetValue_ReturnsBaseValue_WhenNoModifiers()
    {
        var rm = new ResourceManager(100f);
        Assert.AreEqual(100f, rm.GetValue());
        Assert.AreEqual(100f, rm.StartingValue);
    }

    [Test]
    public void Add_ChangesBaseValue_ButNotStartingValue()
    {
        var rm = new ResourceManager(100f);
        rm.Add(-30f);
        Assert.AreEqual(70f, rm.BaseValue);
        Assert.AreEqual(70f, rm.GetValue());
        Assert.AreEqual(100f, rm.StartingValue);
    }

    [Test]
    public void Modifiers_AreAdditive_AndUpdateInPlace()
    {
        var rm = new ResourceManager(10f);
        rm.UpdateModifier("Park", 5f);
        rm.UpdateModifier("Factory", -3f);
        Assert.AreEqual(12f, rm.GetValue());

        rm.UpdateModifier("Park", 1f); // update, not add a second entry
        Assert.AreEqual(8f, rm.GetValue());
        Assert.AreEqual(2, rm.Modifiers.Count);
    }

    [Test]
    public void RemoveModifier_RemovesContribution_AndIgnoresUnknownKeys()
    {
        var rm = new ResourceManager(10f);
        rm.UpdateModifier("Park", 5f);
        rm.RemoveModifier("Park");
        rm.RemoveModifier("DoesNotExist");
        Assert.AreEqual(10f, rm.GetValue());
        Assert.AreEqual(0, rm.Modifiers.Count);
    }

    [Test]
    public void GlobalMultiplier_ScalesBaseAndModifiers()
    {
        var rm = new ResourceManager(10f);
        rm.UpdateModifier("Park", 5f);
        rm.UpdateMultiplier(2f);
        Assert.AreEqual(30f, rm.GetValue()); // (10 + 5) * 2
    }

    [Test]
    public void ModifierMultiplier_OverridesGlobalMultiplier_ForThatKeyOnly()
    {
        var rm = new ResourceManager(10f);
        rm.UpdateModifier("Park", 5f);
        rm.UpdateModifier("Taxes", 4f);
        rm.UpdateMultiplier(2f);
        rm.SetModifierMultiplier("Taxes", 1f); // taxes don't scale with population
        Assert.AreEqual(10f * 2f + 5f * 2f + 4f * 1f, rm.GetValue());
    }
}
#endif
