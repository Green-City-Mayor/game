#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

// Without play mode: open the real scenes and place the turn counter.
// These tests run with playModeTestRunnerEnabled left at 0.
public class PlotBadgeEditModeTests
{
    [Test]
    public void Level1_CityHallAndSchool_ClearTheRoof() => Check("Assets/_/Scenes/Level1.unity");

    [Test]
    public void Level2_CityHallAndSchool_ClearTheRoof() => Check("Assets/_/Scenes/Level2-Costal.unity");

    private static void Check(string scenePath)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var seen = new List<string>();
        int placed = 0;
        foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (behaviour == null || behaviour.GetType().Name != "PlotManagerUI") continue;
            if (!behaviour.gameObject.scene.IsValid()) continue;
            var plot = PlotOf(behaviour);
            if (plot == null || !IsCityHallOrSchool(plot.transform)) continue;
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            behaviour.GetType().GetField("plot", flags).SetValue(behaviour, plot);
            behaviour.GetType().GetMethod("PlaceBadgesAboveBuilding", flags).Invoke(behaviour, null);
            AssertAboveRoof(behaviour, plot);
            seen.Add(plot.name);
            placed++;
        }
        Assert.AreEqual(2, placed, scenePath + " found: " + string.Join(", ", seen));
    }

    private static bool IsCityHallOrSchool(Transform plot)
    {
        for (var t = plot; t != null; t = t.parent)
        {
            if (t.name.Contains("Government") || t.name.Contains("School")) return true;
        }
        return false;
    }

    private static bool IsCityHall(Transform plot)
    {
        for (var t = plot; t != null; t = t.parent)
        {
            if (t.name.Contains("Government")) return true;
        }
        return false;
    }

    private static Component PlotOf(Component ui)
    {
        for (var t = ui.transform; t != null; t = t.parent)
        {
            foreach (var c in t.GetComponents<Component>())
            {
                if (c != null && c.GetType().Name == "PlotController") return c;
            }
        }
        return null;
    }

    private static void AssertAboveRoof(Component ui, Component plot)
    {
        float top = float.NegativeInfinity;
        bool any = false;
        foreach (var renderer in plot.GetComponentsInChildren<Renderer>())
        {
            if (renderer == null || !renderer.enabled) continue;
            if (!any || renderer.bounds.max.y > top)
            {
                top = renderer.bounds.max.y;
                any = true;
            }
        }
        Assert.IsTrue(any, plot.name + " has no renderer");

        Vector3 localTop = ui.transform.InverseTransformPoint(new Vector3(ui.transform.position.x, top, ui.transform.position.z));
        float expected = Mathf.Max(25f, localTop.y + 4f);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var policy = ui.GetType().GetField("policyProgress", flags).GetValue(ui) as Component;
        var disable = ui.GetType().GetField("disableProgress", flags).GetValue(ui) as Transform;
        Assert.AreEqual(expected, ((RectTransform)policy.transform).anchoredPosition.y, 0.05f, plot.name + " turn counter");
        Assert.AreEqual(expected, ((RectTransform)disable).anchoredPosition.y, 0.05f, plot.name + " disabled badge");
        if (IsCityHall(plot.transform))
        {
            Assert.Greater(expected, 25f, "City Hall roof is taller than the old fixed badge height");
        }
    }
}
#endif
