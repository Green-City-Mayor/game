using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using CityProject;
using CityEventSystem;
using GreenCityMayor.Objectives;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Exports game data for the Python simulator in sim/ (see docs/agent/SIMULATOR.md).
///   sim/data/assets.json          every CityProjectSO, CityEventSO, ObjectiveDefinition, ObjectivesConfig
///   sim/data/levels/<Scene>.json  gameplay components of each level scene (managers, plots, tax sliders, event wiring)
/// Values are read through SerializedObject, i.e. exactly what Unity saved, including private [SerializeField]s.
/// Batch: Unity.exe -batchmode -nographics -projectPath . -executeMethod SimExport.ExportBatch  (scripts/export-sim-data.ps1)
/// </summary>
public static class SimExport
{
    private const string OutDir = "sim/data";

    private static readonly HashSet<string> SceneComponentTypes = new()
    {
        "GameManager", "CityResources", "TaxManager", "TaxHappinessManager", "RevenueManager", "PopulationManager",
        "TurnProgressManager", "CityProjectManager", "CityBuildingsManager", "PlotController", "CityEventManager",
        "CityEventSelector", "ObjectivesManager", "TurnTransitionHandler", "TaxManagerUI", "TaxSliderUI",
        "TutorialManager", "GameEventListener", "Slider",
    };

    [MenuItem("Tools/Sim/Export Data For Python Simulator")]
    public static void ExportMenu() => Export();

    public static void ExportBatch()
    {
        int code = 1;
        try { Export(); code = 0; }
        catch (Exception ex) { Debug.LogError($"[SimExport] failed: {ex}"); }
        finally { if (Application.isBatchMode) EditorApplication.Exit(code); }
    }

    private static void Export()
    {
        Directory.CreateDirectory(Path.Combine(OutDir, "levels"));

        var assets = new List<object>();
        foreach (string typeName in new[] { "CityProjectSO", "CityEventSO", "ObjectiveDefinition", "ObjectivesConfig" })
        {
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeName, new[] { "Assets/_" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var obj = AssetDatabase.LoadMainAssetAtPath(path);
                if (obj == null || assets.Any(a => ((Dictionary<string, object>)a)["path"].Equals(path))) continue;
                assets.Add(new Dictionary<string, object>
                {
                    ["path"] = path,
                    ["name"] = obj.name,
                    ["type"] = obj.GetType().Name,
                    ["baseType"] = typeName,
                    ["fields"] = DumpObject(obj),
                });
            }
        }
        File.WriteAllText(Path.Combine(OutDir, "assets.json"), Json.Write(new Dictionary<string, object>
        {
            ["unityVersion"] = Application.unityVersion,
            ["assets"] = assets,
        }));
        Debug.Log($"[SimExport] wrote {assets.Count} assets");

        string originalScene = EditorSceneManager.GetActiveScene().path;
        foreach (var buildScene in EditorBuildSettings.scenes.Where(s => s.enabled))
        {
            string sceneName = Path.GetFileNameWithoutExtension(buildScene.path);
            if (sceneName == "MainMenu") continue;
            var scene = EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Single);
            var components = new List<object>();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var comp in root.GetComponentsInChildren<Component>(true))
                {
                    if (comp == null || !SceneComponentTypes.Contains(comp.GetType().Name)) continue;
                    if (comp is UnityEngine.UI.Slider && comp.GetComponentInParent<TaxSliderUI>(true) == null) continue;
                    components.Add(new Dictionary<string, object>
                    {
                        ["type"] = comp.GetType().Name,
                        ["gameObject"] = HierarchyPath(comp.transform),
                        ["activeInHierarchy"] = comp.gameObject.activeInHierarchy,
                        ["enabled"] = comp is Behaviour b ? b.enabled : true,
                        ["fields"] = DumpObject(comp),
                    });
                }
            }
            File.WriteAllText(Path.Combine(OutDir, "levels", sceneName + ".json"), Json.Write(new Dictionary<string, object>
            {
                ["scene"] = buildScene.path,
                ["buildIndex"] = Array.IndexOf(EditorBuildSettings.scenes, buildScene),
                ["components"] = components,
            }));
            Debug.Log($"[SimExport] {sceneName}: {components.Count} components");
        }
        if (!Application.isBatchMode && !string.IsNullOrEmpty(originalScene))
        {
            EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
        }
    }

    // ---- SerializedObject -> plain dictionaries -------------------------------------------------

    private static readonly HashSet<string> SkipFields = new() { "m_ObjectHideFlags", "m_CorrespondingSourceObject",
        "m_PrefabInstance", "m_PrefabAsset", "m_GameObject", "m_Enabled", "m_EditorHideFlags", "m_Script", "m_Name",
        "m_EditorClassIdentifier", "m_Navigation", "m_Transition", "m_Colors", "m_SpriteState", "m_AnimationTriggers",
        "m_TargetGraphic", "m_FillRect", "m_HandleRect", "m_Interactable" };

    private static Dictionary<string, object> DumpObject(UnityEngine.Object obj)
    {
        var result = new Dictionary<string, object>();
        var so = new SerializedObject(obj);
        var it = so.GetIterator();
        bool enter = true;
        while (it.Next(enter))
        {
            enter = false;
            if (SkipFields.Contains(it.name)) continue;
            result[it.name] = DumpProperty(it);
        }
        return result;
    }

    private static object DumpProperty(SerializedProperty p)
    {
        switch (p.propertyType)
        {
            case SerializedPropertyType.Integer: return p.longValue;
            case SerializedPropertyType.Boolean: return p.boolValue;
            case SerializedPropertyType.Float: return p.floatValue;
            case SerializedPropertyType.String: return p.stringValue;
            case SerializedPropertyType.Enum:
                return p.enumValueIndex >= 0 && p.enumValueIndex < p.enumNames.Length ? p.enumNames[p.enumValueIndex] : (object)p.intValue;
            case SerializedPropertyType.ObjectReference: return Reference(p.objectReferenceValue);
            case SerializedPropertyType.Vector2: return p.vector2Value.ToString();
            case SerializedPropertyType.Vector3: return p.vector3Value.ToString();
            case SerializedPropertyType.Generic:
                if (p.isArray)
                {
                    var list = new List<object>();
                    for (int i = 0; i < p.arraySize; i++) list.Add(DumpProperty(p.GetArrayElementAtIndex(i)));
                    return list;
                }
                var dict = new Dictionary<string, object>();
                var child = p.Copy();
                var end = p.GetEndProperty();
                bool enterChild = true;
                while (child.Next(enterChild) && !SerializedProperty.EqualContents(child, end))
                {
                    enterChild = false;
                    dict[child.name] = DumpProperty(child);
                }
                return dict;
            default:
                return $"<{p.propertyType}>";
        }
    }

    private static object Reference(UnityEngine.Object obj)
    {
        if (obj == null) return null;
        string assetPath = AssetDatabase.GetAssetPath(obj);
        var r = new Dictionary<string, object> { ["name"] = obj.name, ["type"] = obj.GetType().Name };
        if (!string.IsNullOrEmpty(assetPath)) r["path"] = assetPath;
        else if (obj is Component c) r["gameObject"] = HierarchyPath(c.transform);
        else if (obj is GameObject g) r["gameObject"] = HierarchyPath(g.transform);
        return r;
    }

    private static string HierarchyPath(Transform t)
    {
        var parts = new List<string>();
        for (; t != null; t = t.parent) parts.Add(t.name);
        parts.Reverse();
        return string.Join("/", parts);
    }

    // ---- minimal JSON writer --------------------------------------------------------------------

    private static class Json
    {
        public static string Write(object value)
        {
            var sb = new StringBuilder();
            WriteValue(sb, value, 0);
            sb.Append('\n');
            return sb.ToString();
        }

        private static void WriteValue(StringBuilder sb, object v, int indent)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case string s: WriteString(sb, s); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case float f: sb.Append(float.IsFinite(f) ? f.ToString("R", CultureInfo.InvariantCulture) : "null"); break;
                case double d: sb.Append(double.IsFinite(d) ? d.ToString("R", CultureInfo.InvariantCulture) : "null"); break;
                case int or long: sb.Append(Convert.ToString(v, CultureInfo.InvariantCulture)); break;
                case Dictionary<string, object> dict:
                    if (dict.Count == 0) { sb.Append("{}"); break; }
                    sb.Append("{\n");
                    int i = 0;
                    foreach (var kv in dict)
                    {
                        sb.Append(' ', (indent + 1) * 2);
                        WriteString(sb, kv.Key);
                        sb.Append(": ");
                        WriteValue(sb, kv.Value, indent + 1);
                        if (++i < dict.Count) sb.Append(',');
                        sb.Append('\n');
                    }
                    sb.Append(' ', indent * 2).Append('}');
                    break;
                case List<object> list:
                    if (list.Count == 0) { sb.Append("[]"); break; }
                    sb.Append("[\n");
                    for (int j = 0; j < list.Count; j++)
                    {
                        sb.Append(' ', (indent + 1) * 2);
                        WriteValue(sb, list[j], indent + 1);
                        if (j < list.Count - 1) sb.Append(',');
                        sb.Append('\n');
                    }
                    sb.Append(' ', indent * 2).Append(']');
                    break;
                default: WriteString(sb, v.ToString()); break;
            }
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
