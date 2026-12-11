using Buildings;
using CityEventSystem;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using TaxSystem;
using UnityEditor;
using UnityEngine;
using XUGL;

public class CityEventOverride : MonoBehaviour
{
    //CONST
    const int eventName = 0;
    const int eventDescription = 1;
    const int moneyChange = 2;
    const int co2Change = 3;
    const int popChange = 4;
    const int awarenessChange = 5;
    const int resHapChange = 6;
    const int busHapChange = 7;
    const int cityProgModifer = 8;
    const int cityProgTime = 9;
    const int resTaxModifier = 10;
    const int resTimeModifier = 11;
    const int busTaxModifier = 12;
    const int busTimeModifier = 13;
    const int effectBuildings = 14;

    //Const building specific
    const int buildingType = 15;
    const int maxBuildings = 16;
    const int disableTime = 17;
    const int removeActive = 18;
    const int removeCompleted = 19;
    const int damageType = 20;
    const int progModifier = 21;
    const int progTime = 22;

    //CONST event weights
    const int constantProbaility = 24;
    const int co2Weight = 25;
    const int awarenessWeight = 26;
    const int resHapWeight = 27;
    const int busHapWeight = 28;
    public static List<CityEventSO> UploadCityEvents()
    {
#if UNITY_EDITOR
        string path = EditorUtility.OpenFilePanel("Open File", "", "csv");
        if (!string.IsNullOrEmpty(path))
        {
            return LoadCityEventsFromFile(path);
        }
#endif
        Debug.LogWarning("No file selected.");
        return new();
    }
    public static List<CityEventSO> UploadCityEvents(string filePath)
    {
        List<CityEventSO> list = new();
        string[] addlines = File.ReadAllLines(filePath);
        foreach (string line in addlines.Skip(1))
        {
            string[] splitData = line.Split(';');
            if (string.IsNullOrEmpty(splitData[eventName]))
            {
                continue;
            }
            Debug.Log("Parsing: " + line + " | cols" + splitData.Length.ToString());
            bool isBuildingEvent = splitData[effectBuildings] == "TRUE" || splitData[effectBuildings] == "1";
            if (isBuildingEvent)
            {
                list.Add(CreateBuildingEvent(splitData));
            }
            else
            {
                list.Add(CreateCityEvent(splitData));
            }
        }
        return list;
    }

    private static List<CityEventSO> LoadCityEventsFromFile(string path)
    {
        if (path.Length == 0) { return new(); }
        string[] addlines = File.ReadAllLines(path);
        List<CityEventSO> events = new();
        foreach (string line in addlines.Skip(1))
        {
            string[] splitData = line.Split(';');
            if (string.IsNullOrEmpty(splitData[eventName]))
            {
                continue;
            }
            Debug.Log("Parsing: " + line + " | cols" + splitData.Length.ToString());
            bool isBuildingEvent = splitData[effectBuildings] == "TRUE" || splitData[effectBuildings] == "1";
            if (isBuildingEvent)
            {
                var buildingEvent = CreateBuildingEvent(splitData);
                events.Add(buildingEvent);
            }
            else
            {
                var cityEvent = CreateCityEvent(splitData);
                events.Add(cityEvent);
            }
        }
        foreach (var item in events)
        {
            Debug.Log(item.ToString());
        }
        return events;
    }

    private static CityEventSO CreateCityEvent(string[] splitData)
    {
        CityEventSO cityEvent = ScriptableObject.CreateInstance<CityEventSO>();
        cityEvent.eventName = splitData[eventName];
        cityEvent.eventDescription = splitData[eventDescription];
        cityEvent.resourceChange = new()
        {
            [ResourceType.Money] = !string.IsNullOrEmpty(splitData[moneyChange]) ? float.Parse(splitData[moneyChange]) : 0,
            [ResourceType.CO2] = !string.IsNullOrEmpty(splitData[co2Change]) ? float.Parse(splitData[co2Change]) : 0,
            [ResourceType.Awareness] = !string.IsNullOrEmpty(splitData[awarenessChange]) ? float.Parse(splitData[awarenessChange]) : 0,
            [ResourceType.ResidentialHappiness] = !string.IsNullOrEmpty(splitData[resHapChange]) ? float.Parse(splitData[resHapChange]) : 0,
            [ResourceType.BusinessHappiness] = !string.IsNullOrEmpty(splitData[busHapChange]) ? float.Parse(splitData[busHapChange]) : 0,
            [ResourceType.Population] = !string.IsNullOrEmpty(splitData[popChange]) ? float.Parse(splitData[popChange]) : 0
        };

        cityEvent.revenueModifier = new();
        if (!string.IsNullOrEmpty(splitData[resTaxModifier]))
        {
            cityEvent.revenueModifier[TaxType.Resident] = new TempModifier(float.Parse(splitData[resTaxModifier]), int.Parse(splitData[resTimeModifier]));
        }
        if (!string.IsNullOrEmpty(splitData[busTaxModifier]))
        {
            cityEvent.revenueModifier[TaxType.Business] = new TempModifier(float.Parse(splitData[busTaxModifier]), int.Parse(splitData[busTimeModifier]));
        }
        if (!string.IsNullOrEmpty(splitData[cityProgModifer]))
        {
            cityEvent.globalProgressModifer = new TempModifier(float.Parse(splitData[cityProgModifer]), int.Parse(splitData[cityProgTime]));
        }

        //Probabilities
        var constantProb = !string.IsNullOrEmpty(splitData[constantProbaility]) ? float.Parse(splitData[constantProbaility]) : 0;
        if (constantProb > 0)
        {
            cityEvent.eventWeights = new EventWeights(constantProb);
        }
        else
        {
            cityEvent.eventWeights = new EventWeights(
                !string.IsNullOrEmpty(splitData[co2Weight]) ? float.Parse(splitData[co2Weight]) : 0,
                !string.IsNullOrEmpty(splitData[awarenessWeight]) ? float.Parse(splitData[awarenessWeight]) : 0,
                !string.IsNullOrEmpty(splitData[resHapWeight]) ? float.Parse(splitData[resHapWeight]) : 0,
                !string.IsNullOrEmpty(splitData[busHapWeight]) ? float.Parse(splitData[busHapWeight]) : 0
            );
        }

        return cityEvent;
    }

    private static BuildingEventSO CreateBuildingEvent(string[] splitData)
    {
        BuildingEventSO buildingEvent = ScriptableObject.CreateInstance<BuildingEventSO>();
        buildingEvent.Copy(CreateCityEvent(splitData));
        //Buildings
        buildingEvent.removeActivePolicy = splitData[removeActive] == "TRUE" || splitData[removeActive] == "1";
        buildingEvent.removeCompletedPolicy = splitData[removeCompleted] == "TRUE" || splitData[removeActive] == "1";
        buildingEvent.maxBuildings = !string.IsNullOrEmpty(splitData[maxBuildings]) ? int.Parse(splitData[maxBuildings]) : 0;
        buildingEvent.disableDurration = !string.IsNullOrEmpty(splitData[disableTime]) ? int.Parse(splitData[disableTime]) : 0;
        buildingEvent.progressModifier = !string.IsNullOrEmpty(splitData[progModifier]) ? new TempModifier(float.Parse(splitData[progModifier]), int.Parse(splitData[progTime])) : new();
        if (Enum.TryParse(splitData[damageType], out BuildingDamageType myStatus))
        {
            buildingEvent.damageType = myStatus;
        }
        else
        {
            buildingEvent.damageType = BuildingDamageType.None;
        }
        buildingEvent.targetBuildings = new();
        if (!string.IsNullOrEmpty(splitData[buildingType]))
        {
            //string[] buildingTargets = splitData[buildingType].Split(',');
            //foreach (var target in buildingTargets)
            //{
            //    string assetPath = $"Assets/_/ScriptableObjects/Policy/Buildings/{target}.asset";
            //    var dataAsset = AssetDatabase.LoadAssetAtPath<BuildingProjectSO>(assetPath);

            //    if (dataAsset == null)
            //    {
            //        Debug.LogError("CityEventOverride: Failed to load asset at path: " + assetPath);
            //        continue;
            //    }
            //    buildingEvent.targetBuildings.Add(dataAsset);
            //}
        }
        return buildingEvent;
    }
}
