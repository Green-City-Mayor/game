using CityEventSystem;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;

public class CityEventManager : MonoBehaviour
{
    public List<CityEventSO> events;
    public List<CityEventSO> customEvents = new();

    [SerializeField] private CityEventExecutor executor;
    [SerializeField] private CityEventSelector selector;
    [SerializeField] private GameEvent turnStartEvent;

    private void Start()
    {
        Assert.IsNotNull(executor, "CityEventExecutor is not assigned in CityEventManager.");
        Assert.IsNotNull(selector, "CityEventSelector is not assigned in CityEventManager.");
        selector.Init(events);
    }

    public void UploadEvents()
    {
        Debug.Log("Upload events");
        customEvents = CityEventOverride.UploadCityEvents();
        Debug.Log("Events: " + customEvents.Count);
        selector.Init(customEvents);
    }
    public void UploadEvents(string filePath)
    {
        Debug.Log("Upload events");
        customEvents = CityEventOverride.UploadCityEvents(filePath);
        Debug.Log("Events: " + customEvents.Count);
        selector.Init(customEvents);
    }

    public void TriggerEvent()
    {
        CityEventSO selectedEvent = GetEvent();
        if (selectedEvent == null)
        {
            turnStartEvent.Raise();
            return;
        }
        executor.ExecuteEvent(selectedEvent);
    }

    private CityEventSO GetEvent()
    {
        selector.DecrementCooldown();
        selector.UpdateAllProbabilities();
        var selectedEvent = selector.GetRandomEvent();
        if (selectedEvent != null)
            selector.AddEventToCoolDown(selectedEvent);
        return selectedEvent;
    }
}
