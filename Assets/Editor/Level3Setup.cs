using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using AYellowpaper.SerializedCollections;
using Buildings;
using CityProject;
using GreenCityMayor.Level3;
using GreenCityMayor.Objectives;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds Level 3 ("Nerdy Grid") from Level 2 + sim/data/l3_params.json + sim/data/l3_profiles.json.
/// Regenerates everything it owns on every run (safe to re-run after changing the JSON):
///   Assets/_/Scenes/Level3.unity                      copy of Level2-Costal.unity, then configured (see ConfigureScene)
///   Assets/_/ScriptableObjects/Level3/*.asset         profile table, objectives, objectives config
///   MainMenu.unity                                    Level 3 on the right-hand coast, and a future Level 4 pin
///   EditorBuildSettings                               Level3 at build index 4 (= SceneIndex.Level3)
/// Levels 1-2 and their assets are not modified.
/// Batch: scripts/setup-level3.ps1   Menu: Tools > Level 3 > Rebuild Level 3
/// </summary>
public static class Level3Setup
{
    private const string L1Scene = "Assets/_/Scenes/Level1.unity";
    private const string L2Scene = "Assets/_/Scenes/Level2-Costal.unity";
    private const string L3Scene = "Assets/_/Scenes/Level3.unity";
    private const string MenuScene = "Assets/_/Scenes/MainMenu.unity";
    private const string AssetDir = "Assets/_/ScriptableObjects/Level3";

    [MenuItem("Tools/Level 3/Rebuild Level 3")]
    public static void RebuildMenu() => Rebuild();

    public static void RebuildBatch()
    {
        int code = 1;
        try { Rebuild(); code = 0; }
        catch (Exception ex) { Debug.LogError($"[Level3Setup] failed: {ex}"); }
        finally { if (Application.isBatchMode) EditorApplication.Exit(code); }
    }

    private static void Rebuild()
    {
        var prm = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText("sim/data/l3_params.json"));
        var profilesJson = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText("sim/data/l3_profiles.json"));
        float P(string key) => Convert.ToSingle(prm[key], CultureInfo.InvariantCulture);

        if (!AssetDatabase.IsValidFolder(AssetDir)) AssetDatabase.CreateFolder("Assets/_/ScriptableObjects", "Level3");
        var table = BuildProfileTable(profilesJson);
        var config = BuildObjectives(P("start_population"), P("lose_population_below"));

        // Level 1's plot offers, merged into Level 3 below (Level 3 offers every project from both levels).
        EditorSceneManager.OpenScene(L1Scene, OpenSceneMode.Single);
        var l1Offers = Field<SerializedDictionary<BuildingProjectSO, List<CityProjectSO>>>(
                UnityEngine.Object.FindFirstObjectByType<CityProjectManager>(), "defaultPolicies")
            .ToDictionary(kv => kv.Key, kv => kv.Value.ToList());

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(L3Scene) != null) AssetDatabase.DeleteAsset(L3Scene);
        if (!AssetDatabase.CopyAsset(L2Scene, L3Scene)) throw new Exception("copy failed: " + L2Scene);
        var scene = EditorSceneManager.OpenScene(L3Scene, OpenSceneMode.Single);
        ConfigureScene(P, l1Offers, table, config);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("save failed: " + L3Scene);

        AddToBuildSettings();
        AddMenuPoint();
        AssetDatabase.SaveAssets();
        Debug.Log("[Level3Setup] done: " + L3Scene);
    }

    // ------------------------------------------------------------------ scene
    private static void ConfigureScene(Func<string, float> P, Dictionary<BuildingProjectSO, List<CityProjectSO>> l1Offers,
                                       Level3ProfileTable table, ObjectivesConfig config)
    {
        var resources = UnityEngine.Object.FindFirstObjectByType<CityResources>();
        var defaults = Field<SerializedDictionary<ResourceType, float>>(resources, "defaultValue");
        var old = defaults.ToDictionary(kv => kv.Key, kv => kv.Value);
        defaults.Clear();
        defaults.Add(ResourceType.Money, P("start_money"));
        defaults.Add(ResourceType.Population, P("start_population"));
        defaults.Add(ResourceType.Awareness, P("start_awareness"));
        defaults.Add(ResourceType.ResidentialHappiness, old[ResourceType.ResidentialHappiness]);
        defaults.Add(ResourceType.BusinessHappiness, old[ResourceType.BusinessHappiness]);
        defaults.Add(ResourceType.MarineHealth, P("start_marine_health"));
        defaults.Add(ResourceType.CarbonBudget, P("budget"));
        defaults.Add(ResourceType.Emissions, 0f);
        defaults.Add(ResourceType.EmissionsPerCapita, 0f);
        EditorUtility.SetDirty(resources);

        var cpm = UnityEngine.Object.FindFirstObjectByType<CityProjectManager>();
        var offers = Field<SerializedDictionary<BuildingProjectSO, List<CityProjectSO>>>(cpm, "defaultPolicies");
        int added = 0;
        foreach (var (building, list) in l1Offers)
        {
            var merged = offers.TryGetValue(building, out var cur) ? cur.ToList() : new List<CityProjectSO>();
            foreach (var p in list.Where(p => p != null && !merged.Contains(p))) { merged.Add(p); added++; }
            offers[building] = merged;
        }
        EditorUtility.SetDirty(cpm);

        SetFields(UnityEngine.Object.FindFirstObjectByType<GameManager>(), so =>
        {
            so.FindProperty("maxTurns").intValue = Mathf.RoundToInt(P("max_turns"));
            so.FindProperty("winAtTurnLimit").boolValue = true;
        });
        SetFields(UnityEngine.Object.FindFirstObjectByType<RevenueManager>(), so =>
            so.FindProperty("PERSONAL_INCOME_PER_TURN").floatValue = P("income_per_turn"));
        SetFields(UnityEngine.Object.FindFirstObjectByType<PopulationManager>(), so =>
            so.FindProperty("maxPopulation").floatValue = P("max_population"));
        SetFields(UnityEngine.Object.FindFirstObjectByType<ObjectivesManager>(), so =>
            so.FindProperty("objectivesConfig").objectReferenceValue = config);

        var root = new GameObject("Level3");
        var em = root.AddComponent<EmissionsManager>();
        SetFields(em, so =>
        {
            so.FindProperty("profiles").objectReferenceValue = table;
            so.FindProperty("carIntensity").floatValue = P("car_int");
            so.FindProperty("baseTransit").floatValue = P("base_transit");
            so.FindProperty("baseActive").floatValue = P("base_active");
            so.FindProperty("buildingIntensity").floatValue = P("bld_int");
            so.FindProperty("electricityIntensity").floatValue = P("elec_int");
            so.FindProperty("industryIntensity").floatValue = P("ind_int");
            so.FindProperty("embodiedPerMillion").floatValue = P("embodied_per_million");
            so.FindProperty("oceanRunoffPerThousand").floatValue = P("ocean_runoff_per_k");
            so.FindProperty("oceanBaseRecovery").floatValue = P("ocean_base_recovery");
            so.FindProperty("startBudget").floatValue = P("budget");
            so.FindProperty("targetPopulation").floatValue = P("start_population");
            so.FindProperty("losePopulationBelow").floatValue = P("lose_population_below");
            so.FindProperty("gradeA").floatValue = P("grade_a");
            so.FindProperty("gradeB").floatValue = P("grade_b");
        });
        root.AddComponent<Level3HUD>();

        // Top bar: the CO2 slot shows emissions per resident, the ocean slot shows MarineHealth.
        var remap = new Dictionary<ResourceType, (ResourceType to, string format)>
        {
            [ResourceType.CO2] = (ResourceType.EmissionsPerCapita, "0.00' t/res'"),
            [ResourceType.OceanHealth] = (ResourceType.MarineHealth, "0"),
        };
        int slots = 0;
        foreach (var ui in UnityEngine.Object.FindObjectsByType<CityResourcesUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var texts = Field<SerializedDictionary<ResourceType, TextMeshProUGUI>>(ui, "resourceText");
            var formats = Field<SerializedDictionary<ResourceType, string>>(ui, "textFormat");
            foreach (var (from, (to, format)) in remap)
            {
                if (!texts.TryGetValue(from, out var text)) continue;
                texts.Remove(from);
                texts[to] = text;
                formats.Remove(from);
                formats[to] = format;
                slots++;
            }
            EditorUtility.SetDirty(ui);
        }
        foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                     .Where(m => m != null && m.GetType().Name == "ResourceTooltipTrigger"))
        {
            SetFields(mb, so =>
            {
                var type = so.FindProperty("type");
                if (remap.TryGetValue((ResourceType)type.intValue, out var r))
                {
                    type.intValue = (int)r.to;
                    so.FindProperty("stringFormat").stringValue = r.to == ResourceType.MarineHealth ? "N0" : "N2";
                }
            });
        }
        Debug.Log($"[Level3Setup] scene configured: {added} Level 1 projects added to plot offers, {slots} top-bar slots remapped");
    }

    private static void AddToBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != L3Scene).ToList();
        if (scenes.Count != (int)SceneIndex.Level3)
            throw new Exception($"expected {(int)SceneIndex.Level3} scenes before Level3 in build settings, found {scenes.Count}");
        scenes.Add(new EditorBuildSettingsScene(L3Scene, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void AddMenuPoint()
    {
        var scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
        var points = UnityEngine.Object.FindObjectsByType<LevelPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var p in points.Where(p => LevelOf(p) == SceneIndex.Level3 || LevelOf(p) == SceneIndex.Level4))
            UnityEngine.Object.DestroyImmediate(p.gameObject);
        var l2 = points.First(p => p != null && LevelOf(p) == SceneIndex.Level2);
        // Level 2 stores its spot in anchoredPosition; localPosition.xy is 0, so a yaw
        // of that vector only changes depth and the two pins stack as the globe turns.
        // Unity mirrors X when it imports earth.obj, so check spots against the mirrored mesh.
        // Level 3 is a small landmass past the right-hand coast, near the equator.
        // Level 4 keeps the lower front landmass.
        PlacePoint(l2, "Level3Point", SceneIndex.Level3, new Vector2(189.8f, -96.3f), 22.9f);
        PlacePoint(l2, "Level4Point", SceneIndex.Level4, new Vector2(-110.9f, -91.6f), -161.2f);

        var selector = UnityEngine.Object.FindFirstObjectByType<LevelSelector>(FindObjectsInactive.Include);
        var levels = Field<SerializedDictionary<SceneIndex, LevelInfo>>(selector, "levels");
        var sprite = levels.TryGetValue(SceneIndex.Level2, out var l2Info) ? l2Info.levelSprite : null;
        levels[SceneIndex.Level3] = new LevelInfo
        {
            levelSprite = sprite,
            levelName = "Level 3: The Nerdy Grid",
            levelDescription = "The same coastal city, counted the way the atmosphere counts it. Every resident emits every turn " +
                               "against a fixed carbon budget. Nothing removes carbon, electric things are only as clean as the grid, " +
                               "and transit only helps when people ride it. Last 40 turns; you are graded on emissions per resident.",
        };
        levels[SceneIndex.Level4] = new LevelInfo
        {
            levelSprite = sprite,
            levelName = "Level 4",
            levelDescription = "This city is not open yet. Green City Mayor is an open source project, and this level is one you can help build.",
        };
        EditorUtility.SetDirty(selector);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void PlacePoint(LevelPoint source, string name, SceneIndex level, Vector2 anchored, float z)
    {
        var copy = UnityEngine.Object.Instantiate(source.gameObject, source.transform.parent);
        copy.name = name;
        var rt = (RectTransform)copy.transform;
        var pos = rt.localPosition;
        pos.z = z;
        rt.localPosition = pos;
        rt.anchoredPosition = anchored;
        SetFields(copy.GetComponent<LevelPoint>(), so => so.FindProperty("level").intValue = (int)level);
    }

    private static SceneIndex LevelOf(LevelPoint p) => (SceneIndex)new SerializedObject(p).FindProperty("level").intValue;

    // ------------------------------------------------------------------ assets
    private static readonly Dictionary<string, string> ProfileFields = new()
    {
        ["transit"] = "transit", ["k"] = "k", ["active"] = "active", ["ev"] = "ev", ["electrify"] = "electrify",
        ["clean_cap"] = "cleanCap", ["clean_frac"] = "cleanFrac", ["ocean_recovery"] = "oceanRecovery", ["tourism"] = "tourism",
        ["car_mult"] = "carMult", ["bld_demand"] = "bldDemand", ["elec_demand"] = "elecDemand", ["ind"] = "ind",
        ["transit_int_mult"] = "transitIntMult", ["runoff"] = "runoff", ["tourism_mult"] = "tourismMult", ["embodied"] = "embodied",
    };

    private static Level3ProfileTable BuildProfileTable(Dictionary<string, object> json)
    {
        var known = new HashSet<string>(AssetDatabase.FindAssets("t:CityProjectSO", new[] { "Assets/_" })
            .Select(g => AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(g)).name));
        var table = LoadOrCreate<Level3ProfileTable>(AssetDir + "/Level3Profiles.asset");
        table.entries.Clear();
        foreach (var (name, value) in json)
        {
            if (name.StartsWith("_")) continue;
            if (!known.Contains(name)) throw new Exception($"l3_profiles.json: no CityProjectSO asset named '{name}'");
            var entry = new Level3ProfileTable.Entry { project = name };
            foreach (var (key, v) in (Dictionary<string, object>)value)
            {
                if (!ProfileFields.TryGetValue(key, out var field)) throw new Exception($"l3_profiles.json: {name}: unknown key '{key}'");
                typeof(Level3ProfileTable.Entry).GetField(field).SetValue(entry, Convert.ToSingle(v, CultureInfo.InvariantCulture));
                if (key == "embodied") entry.hasEmbodied = true;
            }
            table.entries.Add(entry);
        }
        EditorUtility.SetDirty(table);
        Debug.Log($"[Level3Setup] {table.entries.Count} project profiles");
        return table;
    }

    private static ObjectivesConfig BuildObjectives(float targetPopulation, float losePopulationBelow)
    {
        ResourceObjective Make(string name, ResourceType r, ComparisonType c, float target, string text)
        {
            var o = LoadOrCreate<ResourceObjective>($"{AssetDir}/{name}.asset");
            o.Configure(r, c, target, text);
            EditorUtility.SetDirty(o);
            return o;
        }
        var config = LoadOrCreate<ObjectivesConfig>(AssetDir + "/Level_03_Objectives.asset");
        config.winObjectives = new ObjectiveDefinition[]
        {
            Make("L3_KeepPopulation", ResourceType.Population, ComparisonType.GreaterThanOrEqual, targetPopulation,
                 "After the last turn, have at least {0} residents"),
        };
        config.loseObjectives = new ObjectiveDefinition[]
        {
            Make("L3_Bankrupt", ResourceType.Money, ComparisonType.LessThan, 0, "Money drops below ${0}"),
            Make("L3_BudgetExhausted", ResourceType.CarbonBudget, ComparisonType.LessThanOrEqual, 0, "Carbon budget runs out ({0} kt left)"),
            Make("L3_OceanCollapsed", ResourceType.MarineHealth, ComparisonType.LessThanOrEqual, 0, "Ocean health falls to {0}"),
            Make("L3_ResidentsLeft", ResourceType.Population, ComparisonType.LessThan, losePopulationBelow, "Population falls below {0}"),
        };
        EditorUtility.SetDirty(config);
        return config;
    }

    // ------------------------------------------------------------------ helpers
    private static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static T Field<T>(object obj, string name)
    {
        for (var t = obj.GetType(); t != null; t = t.BaseType)
        {
            var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) return (T)f.GetValue(obj);
        }
        throw new Exception($"{obj.GetType().Name}.{name} not found");
    }

    private static void SetFields(UnityEngine.Object target, Action<SerializedObject> edit)
    {
        if (target == null) throw new Exception("missing component");
        var so = new SerializedObject(target);
        edit(so);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Enough JSON for sim/data/l3_*.json: objects, arrays, strings, numbers (as double), true/false/null.
    private static class MiniJson
    {
        public static object Parse(string s) { int i = 0; var v = Value(s, ref i); return v; }

        private static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        private static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>();
                i++; Ws(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i);
                    string key = Str(s, ref i);
                    Ws(s, ref i); i++; // ':'
                    d[key] = Value(s, ref i);
                    Ws(s, ref i);
                    if (s[i++] == '}') return d;
                }
            }
            if (c == '[')
            {
                var l = new List<object>();
                i++; Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value(s, ref i));
                    Ws(s, ref i);
                    if (s[i++] == ']') return l;
                }
            }
            if (c == '"') return Str(s, ref i);
            if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
            if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
            if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(start, i - start), CultureInfo.InvariantCulture);
        }

        private static string Str(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++; // opening quote
            while (s[i] != '"')
            {
                if (s[i] == '\\') { i++; sb.Append(s[i] == 'n' ? '\n' : s[i]); }
                else sb.Append(s[i]);
                i++;
            }
            i++;
            return sb.ToString();
        }
    }
}
