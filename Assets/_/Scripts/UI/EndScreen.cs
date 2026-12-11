using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using AYellowpaper.SerializedCollections;
using TMPro;
using System;
public class EndScreen : MonoBehaviour
{
    [SerializeField] private SerializedDictionary<ResourceType, TextMeshProUGUI> fields = new();

    private void OnEnable()
    {
        PopulateFields();
    }

    private void PopulateFields()
    {
        foreach (var field in fields)
        {
            field.Value.gameObject.SetActive(false);
        }
        foreach ((ResourceType type, ResourceManager resource) in CityResources.Instance.Resources)
        {
            if (fields.ContainsKey(type)){
                if (type == ResourceType.Money)
                {
                    fields[type].text = $"{type.ToString()}: " + resource.GetValue().ToString("C");
                }
                else if(type == ResourceType.Population)
                {
                    fields[type].text = $"{type.ToString()}: " + resource.GetValue().ToString("N0");
                }
                else
                {
                    fields[type].text = $"{type.ToString()}: " +  resource.GetValue().ToString("N2");
                }
                fields[type].gameObject.SetActive(true);
            }
        }
    }
}
