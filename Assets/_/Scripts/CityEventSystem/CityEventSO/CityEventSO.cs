using AYellowpaper.SerializedCollections;
using System;
using System.Collections.Generic;
using TaxSystem;
using UnityEngine;

namespace CityEventSystem
{
    [CreateAssetMenu(menuName = "CityEvents/CityEvent", order = 0)]
    public class CityEventSO : ScriptableObject
    {
        [Header("Info")]
        public string eventName;
        [TextArea]
        public string eventDescription;
        [Header("City Wide Effects")]
        public SerializedDictionary<ResourceType, float> resourceChange = new();
        public SerializedDictionary<TaxType, TempModifier> revenueModifier = new();
        public TempModifier globalProgressModifer;
        [Header("Weights")]
        public EventWeights eventWeights = new(0, 0, 0, 0);
        public override string ToString()
        {
            return String.Concat(eventName, eventDescription); ;
        }
        public void Copy(CityEventSO cityEvent)
        {
            if (cityEvent == null) return;
            eventName = cityEvent.eventName;
            eventDescription = cityEvent.eventDescription;
            resourceChange = new SerializedDictionary<ResourceType, float>(cityEvent.resourceChange);
            revenueModifier = new SerializedDictionary<TaxType, TempModifier>(cityEvent.revenueModifier);
            globalProgressModifer = new TempModifier(cityEvent.globalProgressModifer);
            eventWeights = new EventWeights(cityEvent.eventWeights);
        }
    }
    [Serializable]
    public class EventWeights
    {
        [Range(0.0f, 1.0f)]
        public float constantOverride = 0f;

        //Order: CO2, Awareness, Residential Happiness, Business Happiness
        [Range(-1.0f, 1.0f)]
        public float co2;

        [Range(-1.0f, 1.0f)]
        public float awareness;

        [Range(-1.0f, 1.0f)]
        public float resHap;

        [Range(-1.0f, 1.0f)]
        public float busHap;

        public EventWeights(float constant)
        {
            this.constantOverride = constant;
        }
        public EventWeights(float co2, float awareness, float resHap, float busHap)
        {
            this.co2 = co2;
            this.awareness = awareness;
            this.resHap = resHap;
            this.busHap = busHap;
        }
        public EventWeights(EventWeights eventWeights)
        {
            if (eventWeights == null) return;
            if (eventWeights.constantOverride > 0)
            {
                constantOverride = eventWeights.constantOverride;
                return;
            }
            co2 = eventWeights.co2;
            awareness = eventWeights.awareness;
            resHap = eventWeights.resHap;
            busHap = eventWeights.busHap;
        }

        public List<float> GetWeights() => new() { co2, awareness, resHap, busHap };
        public override string ToString()
        {
            return $"Constant: {constantOverride}, CO2: {co2}, Awareness: {awareness}, ResHap: {resHap}, BusHap: {busHap}";
        }
    }
    public enum BuildingDamageType { None = 0, Rubble = 1, Fire = 2, Flood = 3 };
}
[Serializable]
public class TempModifier
{
    public float value = 1f;
    public int time = 0;
    public TempModifier() { }
    public TempModifier(TempModifier modifier)
    {
        if (modifier == null) return;
        this.value = modifier.value;
        this.time = modifier.time;
    }
    public TempModifier(float _value, int _time)
    {
        value = _value;
        time = _time;
    }
    public override string ToString()
    {
        return $"Modifer (Value: {value}, Time: {time})";
    }
}
