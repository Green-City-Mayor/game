using Buildings;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class CityProjectGenerator : EditorWindow
{
    # region Consts
    private const string BASESOPATH = "Assets/_/ScriptableObjects/CityProjects/";
    #endregion

    #region File Columns
    const int NAME = 0;
    const int DESCRIPTION = 1;
    const int TURNS = 2;
    const int COST = 3;
    const int COSTPT = 4;
    const int CO2 = 5;
    const int AWARENESS = 6;
    const int RESIDENTIALHAPPINESS = 7;
    const int BUSINESSHAPPINESS = 8;
    const int OCEANHEALTH = 9;
    #endregion

    #region Private Fields
    private TextAsset csvFile;
    private string csvFilePath;
    #endregion

    #region Menu
    [MenuItem("Tools/CityProjectGenerator")]
    private static void ShowWindow()
    {
        CityProjectGenerator window = GetWindow<CityProjectGenerator>("CityProjectSO Generator");
        window.minSize = new Vector2(400f, 300f);
        window.Show();
    }
    #endregion

    #region GUI
    private void OnGUI()
    {
        GUILayout.Label("Import CSV File", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Select Folder Containing Prefabs:", EditorStyles.label);
        csvFile = (TextAsset)EditorGUILayout.ObjectField("CSV File", csvFile, typeof(TextAsset), false);

        EditorGUILayout.Space();
        if (csvFile != null)
        {
            csvFilePath = AssetDatabase.GetAssetPath(csvFile);
            EditorGUILayout.TextField("File Path", csvFilePath);

            if (GUILayout.Button("Process Building CSV"))
            {
                ProcessBuildings(csvFilePath);
            }
            if (GUILayout.Button("Process Policy CSV"))
            {
                ProcessPolicies(csvFilePath);
            }
        }
        else
        {
            EditorGUILayout.HelpBox("Drag a CSV file (TextAsset) here.", MessageType.Info);
        }
    }
    #endregion

    #region Generation
    private void ProcessBuildings(string csvFilePath)
    {
        string[] addlines = File.ReadAllLines(csvFilePath);
        foreach (string line in addlines.Skip(1))
        {
            string[] fields = line.Split(';');
            Debug.Log(string.Join("| ", fields.ToList()));
            if (string.IsNullOrEmpty(fields[NAME]))
                return;
            CreateBuildingProject(fields);
        }
    }
    private void ProcessPolicies(string csvFilePath)
    {
        string[] addlines = File.ReadAllLines(csvFilePath);
        foreach (string line in addlines.Skip(1))
        {
            string[] fields = line.Split(';');
            Debug.Log(string.Join("| ", fields.ToList()));
            if (string.IsNullOrEmpty(fields[NAME]))
                return;
            var buildings = FetchBuildingProjects();
            CreatePolicyProject(fields, buildings[fields[0]]);
        }
    }
    private void CreateBuildingProject(string[] fields)
    {
        var americanCulture = CultureInfo.GetCultureInfo("en-US");
        string name = fields[NAME];
        string assetName = name.Replace(" ", "");
        string path = BASESOPATH + $"Buildings/{assetName}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<BuildingProjectSO>(path);
        if (!Directory.Exists(Path.GetDirectoryName(path)))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
        }
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<BuildingProjectSO>();
            AssetDatabase.CreateAsset(asset, path);
        }
        var description = fields[DESCRIPTION];
        int turns = 1;
        if (float.TryParse(fields[TURNS], out float decimalTurns))
        {
            turns = (int)decimalTurns;
        }
        int cost = 0;
        if (decimal.TryParse(fields[COST], NumberStyles.Currency, americanCulture, out decimal decimalCost))
        {
            cost = (int)Math.Round(decimalCost);
        }
        int costPerTurn = 0;
        if (decimal.TryParse(fields[COSTPT], NumberStyles.Currency, americanCulture, out decimal decimalCostPT))
        {
            costPerTurn = (int)Math.Round(decimalCostPT);
        }
        asset.Init(name, description, turns, cost, costPerTurn);
        float co2 = !string.IsNullOrEmpty(fields[CO2]) ? float.Parse(fields[CO2]) : 0;
        float awareness = !string.IsNullOrEmpty(fields[AWARENESS]) ? float.Parse(fields[AWARENESS]) : 0;
        float resHap = !string.IsNullOrEmpty(fields[RESIDENTIALHAPPINESS]) ? float.Parse(fields[RESIDENTIALHAPPINESS]) : 0;
        float busHap = !string.IsNullOrEmpty(fields[BUSINESSHAPPINESS]) ? float.Parse(fields[BUSINESSHAPPINESS]) : 0;
        float oceanHealth = !string.IsNullOrEmpty(fields[OCEANHEALTH]) ? float.Parse(fields[OCEANHEALTH]) : 0;
        Dictionary<ResourceType, int> yields = new()
        {
            { ResourceType.CO2, (int)co2},
            { ResourceType.Awareness, (int)awareness},
            { ResourceType.ResidentialHappiness,(int) resHap},
            { ResourceType.BusinessHappiness,(int) busHap },
            {ResourceType.OceanHealth,(int) oceanHealth},
        };
        asset.UpdateYields(yields);

        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private Dictionary<string, BuildingProjectSO> FetchBuildingProjects()
    {
        string directory = BASESOPATH + $"Buildings/";
        Dictionary<string, BuildingProjectSO> buildings = new();

        if (!Directory.Exists(directory))
        {
            return buildings;
        }
        string[] folders = { directory };
        var guids = AssetDatabase.FindAssets("t:BuildingProjectSO", folders);
        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            var obj = AssetDatabase.LoadAssetAtPath<BuildingProjectSO>(assetPath);
            if (obj == null)
            {
                Debug.Log($"Could Not Find BuildingProject: {guid}");
                continue;
            }
            buildings[obj.name] = obj;
        }
        return buildings;
    }

    private void CreatePolicyProject(string[] fields, BuildingProjectSO building)
    {
        var americanCulture = CultureInfo.GetCultureInfo("en-US");
        string name = fields[NAME + 1];
        string assetName = name.Replace(" ", "");
        string path = BASESOPATH + $"Policies/{building.name}/{assetName}.asset";
        if (!Directory.Exists(Path.GetDirectoryName(path)))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
        }
        var asset = AssetDatabase.LoadAssetAtPath<PolicyProjectSO>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<PolicyProjectSO>();
            AssetDatabase.CreateAsset(asset, path);
        }
        var description = fields[DESCRIPTION + 1];
        int turns = 1;
        if (float.TryParse(fields[TURNS + 1], out float decimalTurns))
        {
            turns = (int)decimalTurns;
        }
        int cost = 0;
        if (decimal.TryParse(fields[COST + 1], NumberStyles.Currency, americanCulture, out decimal decimalCost))
        {
            cost = (int)Math.Round(decimalCost);
        }
        int costPerTurn = 0;
        if (decimal.TryParse(fields[COSTPT + 1], NumberStyles.Currency, americanCulture, out decimal decimalCostPT))
        {
            costPerTurn = (int)Math.Round(decimalCostPT);
        }
        asset.Init(name, description, turns, cost, costPerTurn);
        asset.UpdateYields(new()
        {
            [ResourceType.CO2] = !string.IsNullOrEmpty(fields[CO2 + 1]) ? int.Parse(fields[CO2 + 1]) : 0,
            [ResourceType.Awareness] = !string.IsNullOrEmpty(fields[AWARENESS + 1]) ? int.Parse(fields[AWARENESS + 1]) : 0,
            [ResourceType.ResidentialHappiness] = !string.IsNullOrEmpty(fields[RESIDENTIALHAPPINESS + 1]) ? int.Parse(fields[RESIDENTIALHAPPINESS + 1]) : 0,
            [ResourceType.BusinessHappiness] = !string.IsNullOrEmpty(fields[BUSINESSHAPPINESS + 1]) ? int.Parse(fields[BUSINESSHAPPINESS + 1]) : 0,
            [ResourceType.OceanHealth] = !string.IsNullOrEmpty(fields[OCEANHEALTH + 1]) ? int.Parse(fields[OCEANHEALTH + 1]) : 0,
        });
        asset.SetBuildingProject(building);
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
    #endregion
}
