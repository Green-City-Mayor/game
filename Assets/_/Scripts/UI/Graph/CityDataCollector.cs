using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using AYellowpaper.SerializedCollections;
using Resources = CityResources;
public class CityDataCollector : MonoBehaviour
{
    [SerializeField] private SerializedDictionary<string, List<float>> cityResourcesOverTime = new();    
    public UnityAction OnCityDataInit;
    public UnityAction OnCityDataUpdated;
    void Start()
    {
        float money = Mathf.Round(Resources.Instance.GetResourceValue(ResourceType.Money));
        cityResourcesOverTime.Add("Money", new() { money });
        cityResourcesOverTime.Add("Population", new() { Resources.Instance.GetResourceValue(ResourceType.Population) });
        cityResourcesOverTime.Add("CO2", new() { Resources.Instance.GetResourceValue(ResourceType.CO2)});
        cityResourcesOverTime.Add("Residential Happiness", new() { Resources.Instance.GetResourceValue(ResourceType.ResidentialHappiness)});
        cityResourcesOverTime.Add("Business Happiness", new() { Resources.Instance.GetResourceValue(ResourceType.BusinessHappiness)});
        cityResourcesOverTime.Add("Awareness", new() { Resources.Instance.GetResourceValue(ResourceType.Awareness)});
        OnCityDataInit?.Invoke();
        Debug.Log("City Data Init");
    }
    [ContextMenu("Update City Data")]
    public void UpdateCityData()
    {
        float money = Mathf.Round(Resources.Instance.GetResourceValue(ResourceType.Money));
        cityResourcesOverTime["Money"].Add(money);
        cityResourcesOverTime["Population"].Add(Resources.Instance.GetResourceValue(ResourceType.Population));
        cityResourcesOverTime["CO2"].Add(Resources.Instance.GetResourceValue(ResourceType.CO2));
        cityResourcesOverTime["Residential Happiness"].Add(Resources.Instance.GetResourceValue(ResourceType.ResidentialHappiness));
        cityResourcesOverTime["Business Happiness"].Add(Resources.Instance.GetResourceValue(ResourceType.BusinessHappiness));
        cityResourcesOverTime["Awareness"].Add(Resources.Instance.GetResourceValue(ResourceType.Awareness));
        OnCityDataUpdated?.Invoke();
    }
    public Dictionary<string, List<float>> GetCityData => cityResourcesOverTime;
    public List<float> GetCityResourceData(string key) => cityResourcesOverTime.GetValueOrDefault(key, null);
}
