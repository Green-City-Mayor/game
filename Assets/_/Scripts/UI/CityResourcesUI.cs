using AYellowpaper.SerializedCollections;
using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class CityResourcesUI : MonoBehaviour
{
    [SerializeField] private SerializedDictionary<ResourceType, TextMeshProUGUI> resourceText = new();
    [SerializeField] private SerializedDictionary<ResourceType, string> textFormat = new();

    private void OnEnable()
    {
        CityResources.Instance.resourceValueUpdateEvent += OnResourceChange;
    }
    private void OnDisable()
    {
        CityResources.Instance.resourceValueUpdateEvent -= OnResourceChange;
    }

    private void Start()
    {
        foreach (var (type, text) in resourceText)
        {
            OnResourceChange(type, CityResources.Instance.GetResourceValue(type));
        }
    }

    private void OnResourceChange(ResourceType type, float value)
    {
        if (resourceText.ContainsKey(type)) {            
            resourceText[type].text = value.ToString(textFormat.GetValueOrDefault(type, "0.00"));
        }
    }
}
