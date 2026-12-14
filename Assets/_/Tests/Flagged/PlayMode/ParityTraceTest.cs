#if UNITY_INCLUDE_TESTS && GREENCITY_FULL_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Buildings;
using CityProject;
using GreenCityMayor.Objectives;
using NUnit.Framework;
using TaxSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Replays every scripted plan in sim/parity/plans/*.json in the real game (random events off) and
// writes a per-turn trace to TestResults/parity/<plan>.json. sim/parity.py replays the same plans in
// the Python simulator and compares. See docs/agent/SIMULATOR.md.
// Run: scripts/run-tests.ps1 -Platform PlayMode -Filter ParityTraceTest   (or scripts/check-parity.ps1)
public class ParityTraceTest
{
    [Serializable] private class PlanAction { public int turn; public string type; public string target; public string project; public float value; }
    [Serializable] private class Plan { public string level; public int turns; public List<PlanAction> actions = new(); }

    private static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

    [UnityTest]
    public IEnumerator ParityTraces_AllPlans()
    {
        // Scene noise (e.g. NPC NavMesh errors on load) is irrelevant here; the trace values are what we check.
        LogAssert.ignoreFailingMessages = true;
        string planDir = Path.Combine(ProjectRoot, "sim", "parity", "plans");
        string outDir = Path.Combine(ProjectRoot, "TestResults", "parity");
        Directory.CreateDirectory(outDir);
        string[] planFiles = Directory.GetFiles(planDir, "*.json").OrderBy(p => p).ToArray();
        Assert.IsNotEmpty(planFiles, "No plans in " + planDir);

        foreach (string planFile in planFiles)
        {
            var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(planFile));
            string name = Path.GetFileNameWithoutExtension(planFile);
            var records = new List<string>();
            string outcome = null;

            yield return SceneManager.LoadSceneAsync(plan.level, LoadSceneMode.Single);
            yield return null;
            yield return null;
            var selector = UnityEngine.Object.FindFirstObjectByType<CityEventSelector>();
            if (selector != null) selector.SetEventThreshold(0f);
            var handler = UnityEngine.Object.FindFirstObjectByType<TurnTransitionHandler>();
            var objectives = UnityEngine.Object.FindFirstObjectByType<ObjectivesManager>();
            string turnEndOrder = TurnEndOrderJson();
            Time.timeScale = 20f;

            bool? won = null;
            Action<bool> onEnded = w => won = w;
            GameManager.GameEnded += onEnded;
            records.Add(Snapshot("start", new List<string>()));
            for (int i = 0; i < plan.turns; i++)
            {
                int turn = GameManager.Instance.Turn;
                var results = plan.actions.Where(a => a.turn == turn).Select(Apply).ToList();
                records.Add(Snapshot("afterActions", results));

                handler.EndTurn();
                float start = Time.realtimeSinceStartup;
                while (GameManager.Instance.Turn == turn && Time.realtimeSinceStartup - start < 3f) yield return null;
                if (GameManager.Instance.Turn == turn)
                {
                    outcome = won.HasValue ? (won.Value ? "win" : "lose")
                        : objectives.WinObjectives.Count > 0 && objectives.WinObjectives.All(o => o.IsMet) ? "win" : "lose";
                    records.Add(Snapshot("end", new List<string>()));
                    break;
                }
                records.Add(Snapshot("afterEndTurn", new List<string>()));
            }
            Time.timeScale = 1f;
            GameManager.GameEnded -= onEnded;

            string json = "{\n\"plan\": " + Str(name) + ",\n\"level\": " + Str(plan.level) + ",\n\"outcome\": " +
                          (outcome == null ? "null" : Str(outcome)) + ",\n\"turnEndOrder\": " + turnEndOrder +
                          ",\n\"records\": [\n" + string.Join(",\n", records) + "\n]\n}\n";
            File.WriteAllText(Path.Combine(outDir, name + ".json"), json);
            Debug.Log($"[Parity] {name}: {records.Count} records, outcome={outcome ?? "none"}");
        }
    }

    private static string Apply(PlanAction a)
    {
        bool ok = false;
        var money = CityResources.Instance.GetResourceValue(ResourceType.Money);
        var plot = a.type == "tax" ? null : FindPlot(a.target);
        switch (a.type)
        {
            case "tax":
                TaxManager.Instance.UpdateTaxModifier((TaxType)Enum.Parse(typeof(TaxType), a.target), a.value);
                ok = true;
                break;
            case "start":
                var project = plot.Projects().FirstOrDefault(p => p != null && p.name == a.project);
                var buildings = UnityEngine.Object.FindFirstObjectByType<CityBuildingsManager>();
                ok = project != null && plot.ProjectController.ActiveProject == null && !plot.IsDisabled
                     && money - project.Cost >= 0
                     && (project is not BuildingProjectSO b || buildings.CanBuildBuilding(b));
                if (ok) plot.StartProject(project);
                break;
            case "cancel":
                ok = plot.ProjectController.ActiveProject != null;
                if (ok) plot.CancelProject();
                break;
            case "teardown":
                var bm = UnityEngine.Object.FindFirstObjectByType<CityBuildingsManager>();
                ok = !CityProjectManager.Instance.NonDestructableBuildings.Contains(plot.CurrentBuilding) && money >= bm.TeardownCost;
                if (ok)
                {
                    CityResources.Instance.UpdateResource(ResourceType.Money, -bm.TeardownCost);
                    plot.TearDown();
                }
                break;
            default:
                throw new ArgumentException("unknown action type " + a.type);
        }
        return "{" + $"\"turn\": {a.turn}, \"type\": {Str(a.type)}, \"target\": {Str(a.target)}, \"project\": {Str(a.project ?? "")}, \"value\": {F(a.value)}, \"ok\": {(ok ? "true" : "false")}" + "}";
    }

    // GameEvent.Raise calls listeners last-registered-first. Registration order (OnEnable during scene load)
    // differs between runs, and PopulationManager-vs-plots order changes results slightly. Record it per trace.
    private static string TurnEndOrderJson()
    {
        var listener = UnityEngine.Object.FindObjectsByType<GameEventListener>(FindObjectsSortMode.None)
            .FirstOrDefault(l => l.gameEvent != null && l.gameEvent.name == "TurnEndEvent");
        if (listener == null) return "[]";
        var order = Enumerable.Range(0, listener.gameEvent.listeners.Count).Reverse()
            .Select(i => listener.gameEvent.listeners[i])
            .Where(l => l != null)
            .Select(l => Str(HierarchyPath(l.transform)));
        return "[" + string.Join(", ", order) + "]";
    }

    private static PlotController FindPlot(string path)
    {
        var plot = UnityEngine.Object.FindObjectsByType<PlotController>(FindObjectsSortMode.None).FirstOrDefault(p => HierarchyPath(p.transform) == path);
        Assert.IsNotNull(plot, "No plot at " + path);
        return plot;
    }

    private static string Snapshot(string phase, List<string> actionResults)
    {
        var sb = new StringBuilder();
        sb.Append("{\"phase\": ").Append(Str(phase)).Append(", \"turn\": ").Append(GameManager.Instance.Turn);
        sb.Append(", \"resources\": {");
        sb.Append(string.Join(", ", CityResources.Instance.ResourceTypes.Select(t => Str(t.ToString()) + ": " + F(CityResources.Instance.GetResourceValue(t)))));
        sb.Append("}, \"taxes\": {");
        sb.Append(string.Join(", ", TaxManager.Instance.Taxes.Select(kv => Str(kv.Key.ToString()) + ": " + F(kv.Value.TaxValue))));
        sb.Append("}, \"progressRate\": ").Append(F(TurnProgressManager.Instance.ProgressionRate));
        sb.Append(", \"plots\": [");
        var plots = UnityEngine.Object.FindObjectsByType<PlotController>(FindObjectsSortMode.None).OrderBy(p => HierarchyPath(p.transform));
        sb.Append(string.Join(", ", plots.Select(p =>
        {
            var active = p.ProjectController.ActiveProject;
            return "{" + $"\"id\": {Str(HierarchyPath(p.transform))}, \"building\": {Str(p.CurrentBuilding.name)}, " +
                   $"\"active\": {(active == null ? "null" : Str(active.CityProjectSO.name))}, \"activeTime\": {F(active?.TimeActive ?? 0f)}, " +
                   $"\"completed\": [{string.Join(", ", p.ProjectController.CompletedProjects.Select(c => Str(c.name)))}]" + "}";
        })));
        sb.Append("], \"actions\": [").Append(string.Join(", ", actionResults)).Append("]}");
        return sb.ToString();
    }

    private static string HierarchyPath(Transform t)
    {
        var parts = new List<string>();
        for (; t != null; t = t.parent) parts.Add(t.name);
        parts.Reverse();
        return string.Join("/", parts);
    }

    private static string F(float f) => f.ToString("R", CultureInfo.InvariantCulture);
    private static string Str(string s) => "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
}
#endif
