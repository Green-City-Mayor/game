using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CityEventDebugUI : MonoBehaviour
{
    private CityEventSelector eventSelector;
    [SerializeField] private TextMeshProUGUI cityValuesText;
    [SerializeField] private TextMeshProUGUI eventListText;
    [SerializeField] private TextMeshProUGUI eventThresholdText;
    private void Start()
    {
        eventSelector = FindObjectOfType<CityEventSelector>();
        eventSelector.EventsUpdatedEvent += OnEventsUpdated;
        eventThresholdText.text = "Event Threshold: " + eventSelector.EventThreshold.ToString();
        OnEventsUpdated();
    }
    private void OnEventsUpdated()
    {
        if (eventSelector == null)
        {
            return;
        }
        var events = eventSelector.Events;
        var vals = eventSelector.GetValues();
        cityValuesText.text = "";
        cityValuesText.text += $"CO2: {vals[0]}\n";
        cityValuesText.text += $"Awarenes: {vals[1]}\n";
        cityValuesText.text += $"ResHap: {vals[2]}\n";
        cityValuesText.text += $"BusHap: {vals[3]}\n";
        
        eventListText.text = "";
        foreach (var item in events)
        {
            eventListText.text += $"{item.EventSO.eventName}: {Mathf.RoundToInt(item.Probability * 100)}%\n";
        }
    }

    public void UpdateEventThreshold(float value)
    {
        if (eventSelector == null) { return; }
        value = Mathf.Round(value * 100) / 100;
        eventSelector.SetEventThreshold(value);
        eventThresholdText.text = "Event Threshold: " + value.ToString();
    }
}
