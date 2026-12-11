using UnityEngine;
using AYellowpaper.SerializedCollections;
using UnityEngine.Events;
using System.Collections.Generic;
using System;
using System.Linq;
public class CityResources : MonoBehaviour
{
    [Tooltip("Default")]
    [SerializeField] private SerializedDictionary<ResourceType, float> defaultValue = new();
    [SerializeField] private SerializedDictionary<ResourceType, SerializedDictionary<string, float>> defaultModifiers = new();

    [Tooltip("Active")]
    [SerializeField] private SerializedDictionary<ResourceType, ResourceManager> resources = new();
    public Dictionary<ResourceType, ResourceManager> Resources => resources;
    public IReadOnlyList<ResourceType> ResourceTypes => resourceTypes;

    public UnityAction<ResourceType> resourceUpdateEvent;
    public UnityAction<ResourceType, float> resourceValueUpdateEvent;
    private IReadOnlyList<ResourceType> resourceTypes;

    public static CityResources Instance { get; private set; }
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
        resources = new();
        resourceTypes = defaultValue.Keys.ToList();
        foreach (ResourceType type in resourceTypes)
        {
            resources[type] = new ResourceManager(defaultValue.GetValueOrDefault(type, 0));
            if (defaultModifiers.ContainsKey(type))
            {
                var modifier = defaultModifiers[type];
                foreach (var key in modifier.Keys)
                {
                    resources[type].UpdateModifier(key, modifier[key]);
                }
            }
            resourceUpdateEvent?.Invoke(type);
            resourceValueUpdateEvent?.Invoke(type, resources[type].GetValue());
        }
    }
    public void UpdateResource(ResourceType type, float amount)
    {
        if (!resources.ContainsKey(type)) { return; }
        resources[type].Add(amount);
        resourceUpdateEvent?.Invoke(type);
        resourceValueUpdateEvent?.Invoke(type, resources[type].GetValue());
    }

    public void UpdateResourceMultiplier(ResourceType type, float multiplier)
    {
        if (!resources.ContainsKey(type)) { return; }
        resources[type].UpdateMultiplier(multiplier);
        resourceUpdateEvent?.Invoke(type);
        resourceValueUpdateEvent?.Invoke(type, resources[type].GetValue());
    }

    public void UpdateResourceModifier(ResourceType type, string key, float amount)
    {
        if (!resources.ContainsKey(type)) { return; }
        resources[type].UpdateModifier(key, amount);
        resourceUpdateEvent?.Invoke(type);
        resourceValueUpdateEvent?.Invoke(type, resources[type].GetValue());
    }


    public void SetResourceModifierMultiplier(ResourceType type, string key, float multiplier)
    {
        if (!resources.ContainsKey(type)) { return; }
        resources[type].SetModifierMultiplier(key, multiplier);
        resourceUpdateEvent?.Invoke(type);
        resourceValueUpdateEvent?.Invoke(type, resources[type].GetValue());
    }

    public void RemoveResourceModifier(ResourceType type, string key)
    {
        if (!resources.ContainsKey(type)) { return; }
        resources[type].RemoveModifier(key);
        resourceUpdateEvent?.Invoke(type);
        resourceValueUpdateEvent?.Invoke(type, resources[type].GetValue());
    }

    public bool HasResource(ResourceType type)
    {
        return resources.ContainsKey(type);
    }

    public float GetResourceValue(ResourceType type)
    {
        if (!resources.ContainsKey(type)) { return 0f; }
        return resources[type].GetValue();
    }

    public ResourceManager GetResourceManager(ResourceType type)
    {
        if (!resources.ContainsKey(type)) { return null; }
        return resources[type];
    }

    public Dictionary<string, float> GetResourceModifiers(ResourceType type)
    {
        if (!resources.ContainsKey(type)) { return new Dictionary<string, float>(); }
        return resources[type].Modifiers;
    }
}
