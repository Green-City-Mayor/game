using AYellowpaper.SerializedCollections;
using CityEventSystem;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public class CityEventSelector : MonoBehaviour
{
    [Tooltip("Chance of Event triggering")]
    [SerializeField] private float eventThreshold = 0.05f;
    [SerializeField] List<EventWithPropability> events;
    [SerializeField] SerializedDictionary<CityEventSO, int> onCooldown = new();
    [SerializeField] private int eventCoolDown = 10;

    public List<EventWithPropability> Events => events;
    public float EventThreshold => eventThreshold;

    public UnityAction EventsUpdatedEvent;

    public void Init(List<CityEventSO> baseEvents)
    {
        events.Clear();
        List<float> values = GetValues();
        for (int i = 0; i < baseEvents.Count; i++)
        {
            onCooldown.Add(baseEvents[i], eventCoolDown);
        }
    }
    public CityEventSO GetRandomEvent()
    {
        if (events.Count == 0) { return null; }
        float eventChance = UnityEngine.Random.Range(0f, 1f);
        Debug.Log("Get Event: " + eventChance.ToString());
        if (eventChance > eventThreshold) { return null; }

        //Get Highest Probability
        var total = events.Sum(e => e.Probability);
        float target = UnityEngine.Random.Range(0f, total);
        var sortedEvents = events.OrderBy(e => -e.Probability).ToList();
        foreach (var e in sortedEvents)
        {
            if (e.Probability > target) { return e.EventSO; }
            target -= e.Probability;
        }
        return events[0].EventSO;
    }
    public void AddEventToCoolDown(CityEventSO eventSO)
    {
        var index = events.FindIndex(x => x.EventSO == eventSO);
        if (index >= 0)
        {
            onCooldown.Add(eventSO, eventCoolDown);
            events.RemoveAt(index);
        }
    }
    public void DecrementCooldown()
    {
        foreach (var key in onCooldown.Keys.ToArray())
        {
            onCooldown[key]--;
            if (onCooldown[key] <= 0)
            {
                events.Add(new EventWithPropability(key));
                onCooldown.Remove(key);
            }
        }
    }
    public List<float> GetValues()
    {
        float co2Value = CityResources.Instance.GetResourceValue(ResourceType.CO2);
        float awarenessValue = CityResources.Instance.GetResourceValue(ResourceType.Awareness);
        float resHapValue = CityResources.Instance.GetResourceValue(ResourceType.ResidentialHappiness);
        float busHapVal = CityResources.Instance.GetResourceValue(ResourceType.BusinessHappiness);
        //Debug.Log($"{co2Value}, {awarenessValue}, {resHapValue}, {busHapVal}");
        List<float> values = new()
        {
            NormalizeValue(co2Value, 0, 100),
            NormalizeValue(awarenessValue, 0, 100),
            NormalizeValue(resHapValue, -10, 15),
            NormalizeValue(busHapVal, -10, 15)
        };
        //Debug.Log("Recent Values: "+String.Join(", ",values));
        return values;
    }
    public float NormalizeValue(float value, float min, float max)
    {
        return Mathf.Clamp(-1 + 2 * (value - min) / (max - min), -1.0f, 1.0f);
    }
    public void UpdateAllProbabilities()
    {
        if (events.Count == 0) { return; }
        List<float> values = GetValues();
        for (int i = 0; i < events.Count; i++)
        {
            events[i].UpdateProbability(values);
        }
        EventsUpdatedEvent?.Invoke();
    }
    public void SetEventThreshold(float theshold)
    {
        eventThreshold = theshold;
    }
}

[Serializable]
public class EventWithPropability
{
    [SerializeField] private CityEventSO eventSO;
    [SerializeField] private float probability;

    public EventWithPropability(CityEventSO eventSO)
    {
        this.eventSO = eventSO;
        if (eventSO.eventWeights.constantOverride > 0) { probability = eventSO.eventWeights.constantOverride; }
    }
    public CityEventSO EventSO => eventSO;
    public float Probability => probability;
    public void UpdateProbability(List<float> values)
    {
        if (eventSO.eventWeights.constantOverride > 0) { return; }
        List<float> eventWeights = eventSO.eventWeights.GetWeights();
        if (values.Count != eventWeights.Count)
        {
            Debug.LogError("Values count does not match event weights count");
            return;
        }
        float rawProbability = 0;
        for (int i = 0; i < values.Count; i++)
        {
            if (eventWeights[i] != 0)
            {
                rawProbability += eventWeights[i] * values[i];
            }
        }
        int count = eventWeights.Count(x => x != 0);
        if (count == 0)
        {
            probability = 0;
            return;
        }
        float unRoundedProb = (rawProbability + count) / (count * 2);
        //1 / (1 + Mathf.Exp(-rawProbability));
        probability = Mathf.Round(unRoundedProb * 100) / 100;
    }
}



