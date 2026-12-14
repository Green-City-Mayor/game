using UnityEngine;
using TMPro;

// Append only: values are serialized as ints in scenes/assets. The last four are Level 3 only (EmissionsManager).
public enum ResourceType { Money, CO2, Population, Awareness, ResidentialHappiness, BusinessHappiness, OceanHealth,
    CarbonBudget, Emissions, EmissionsPerCapita, MarineHealth }
public class ResourcesUI : MonoBehaviour
{
    public int Money => (int)CityResources.Instance.GetResourceValue(ResourceType.Money);
    public int MaxDebt = -500000;
    public float CO2 => (int)CityResources.Instance.GetResourceValue(ResourceType.CO2);
    public float MaxCO2 = 100f;
    public float ResidentialHappiness => (int)CityResources.Instance.GetResourceValue(ResourceType.ResidentialHappiness);
    public float BusinessHappiness => (int)CityResources.Instance.GetResourceValue(ResourceType.BusinessHappiness);
    public float Awareness => (int)CityResources.Instance.GetResourceValue(ResourceType.Awareness);
    public int Population => (int)CityResources.Instance.GetResourceValue(ResourceType.Population);
    public int MaxPopulation;
    public int MinPopulation;
    public int TurnNumber = 0;
    public int MaxTurns = 3;


}
