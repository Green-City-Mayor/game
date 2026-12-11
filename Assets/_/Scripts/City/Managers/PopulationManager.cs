using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PopulationManager : MonoBehaviour
{
    /*
    */
    // The capacity of the city, approaching which baseline happiness and happiness from buildings etc decreases.
    // (Not necessarily from taxes though). Note that it is not a hard population limit, and it may be possible to go beyond
    // this capacity with certain policies etc. Conversely, the player may struggle to reach even a lower population number if the taxes are high, etc.
    // In the future capacity could potentially vary by building/policy/... or
    // there could be capacity upgrades for some buildings or when you build two copies of a building, it could double capacity, etc.
    [SerializeField] private float maxPopulation = 1000000;
    [SerializeField] private int minPopulation = 10000;
    public static PopulationManager Instance;
    private void Awake()
    {
        if (Instance == null)
        {

            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    private void Start()
    {
        UpdateHappinessMultiplier();
    }
    public float CalculateResPopulationGrowth()
    {
        return CityResources.Instance.GetResourceValue(ResourceType.Population) *
            CityResources.Instance.GetResourceValue(ResourceType.ResidentialHappiness) / 100;
    }
    public float CalculateBusPopulationGrowth()
    {
        return CityResources.Instance.GetResourceValue(ResourceType.Population) *
            CityResources.Instance.GetResourceValue(ResourceType.BusinessHappiness) / 100;
    }
    //TODO Finalize Population Growth Formula
    public float CalculatePopulationGrowth()
    {
        // averaging for symmetry with the revenue formula where we also average residential & business
        return (CalculateBusPopulationGrowth() + CalculateResPopulationGrowth()) / 2;
    }
    public void BeforeTurnEnd()
    {
    }
    private void UpdateHappinessMultiplier()
    {
        // logistic formula; will normally approach capacity. The multiplier can be negative as well.
        float capacity = CityResources.Instance.GetResourceValue(ResourceType.Population) / maxPopulation;
        float resHap = CityResources.Instance.GetResourceManager(ResourceType.ResidentialHappiness).BaseValue;
        float busHap = CityResources.Instance.GetResourceManager(ResourceType.BusinessHappiness).BaseValue;

        //Round to first decimal position
        float resHapConsumed = Mathf.Round(capacity * resHap * 10f) / 10f;
        float busHapConsumed = Mathf.Round(capacity * busHap * 10f) / 10f;
        CityResources.Instance.UpdateResourceModifier(ResourceType.ResidentialHappiness, "Population", -resHapConsumed);
        CityResources.Instance.UpdateResourceModifier(ResourceType.BusinessHappiness, "Population", -busHapConsumed);
        //float multiplier = 1.0f - capacity;
        //CityResources.Instance.UpdateResourceMultiplier(ResourceType.ResidentialHappiness, multiplier);
        //CityResources.Instance.UpdateResourceMultiplier(ResourceType.BusinessHappiness, multiplier);
    }
    public void OnTurnEnd()
    {
        float growth = CalculatePopulationGrowth();
        float pop = CityResources.Instance.GetResourceValue(ResourceType.Population);
        if (pop + growth < minPopulation)
        {
            growth = minPopulation - pop;
        }
        CityResources.Instance.UpdateResource(ResourceType.Population, growth);
        UpdateHappinessMultiplier();
    }
}
