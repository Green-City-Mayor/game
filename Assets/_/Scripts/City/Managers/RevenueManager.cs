using AYellowpaper.SerializedCollections;
using System.Collections.Generic;
using System.Linq;
using TaxSystem;
using UnityEngine;
using UnityEngine.Assertions;
using static UnityEngine.Rendering.DebugUI;

public class RevenueManager : MonoBehaviour
{
    public static RevenueManager Instance;

    [SerializeField] private CityBuildingsManager cityBuildingsManager;
    [SerializeField] private SerializedDictionary<TaxType, TempModifier> tempModifiers = new();
    [SerializeField] private float PERSONAL_INCOME_PER_TURN = 5f;
    private void Awake()
    {
        if (Instance == null)
        {

            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        if (cityBuildingsManager == null)
        {
            cityBuildingsManager = FindFirstObjectByType<CityBuildingsManager>();
            Assert.IsNotNull(cityBuildingsManager);
        }
    }
    public void AddTempModifier(TaxType type, TempModifier modifier)
    {
        tempModifiers[type] = new TempModifier(modifier);
    }
    public float CalculateRevenue()
    {
        float population = CityResources.Instance.GetResourceValue(ResourceType.Population);
        var taxs = TaxManager.Instance.Taxes;
        var resMod = tempModifiers.ContainsKey(TaxType.Resident) ? tempModifiers[TaxType.Resident].value : 1f;
        var busMod = tempModifiers.ContainsKey(TaxType.Business) ? tempModifiers[TaxType.Business].value : 1f;
        float resRevenue = (population * PERSONAL_INCOME_PER_TURN * taxs[TaxType.Resident].TaxValue);
        float busRevenue = (population * PERSONAL_INCOME_PER_TURN * taxs[TaxType.Business].TaxValue);
        float revenue = Mathf.FloorToInt(((resRevenue * resMod) + (busRevenue * busMod)) / 2);

        Debug.Log($"Base Rev: {resRevenue} | {busRevenue}");
        Debug.Log($"Mods: {resMod} | {busMod}");
        return revenue;
    }
    public float CalculateNetRevenue()
    {
        float netRevenue = CalculateRevenue();
        foreach (PlotController plot in cityBuildingsManager.Plots)
        {
            float value = plot.BuildingYield(ResourceType.Money);
            if (value == 0)
            {
                continue;
            }
            netRevenue += value;
        }
        foreach (KeyValuePair<string, float> modifier in CityResources.Instance.GetResourceModifiers(ResourceType.Money))
        {
            if (modifier.Value == 0f)
            {
                continue;
            }
            netRevenue += modifier.Value;
        }
        return netRevenue;
    }
    public void BeforeTurnEnd()
    {
        CityResources.Instance.UpdateResource(ResourceType.Money, CalculateRevenue());
        foreach (var key in tempModifiers.Keys.ToList())
        {
            if (tempModifiers[key] == null) { continue; }
            tempModifiers[key].time -= 1;
            if (tempModifiers[key].time <= 0)
            {
                tempModifiers[key].value = 1f;
                tempModifiers[key].time = 0;
            }
        }
    }
}
