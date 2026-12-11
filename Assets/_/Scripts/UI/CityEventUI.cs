using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CityEventSystem
{
    public class CityEventUI : MonoBehaviour
    {
        [SerializeField] private Transform popupTransform;
        [SerializeField] private TextMeshProUGUI header;
        [SerializeField] private TextMeshProUGUI description;
        [SerializeField] private TextMeshProUGUI effects;
        [SerializeField] private TextMeshProUGUI buildings;

        public void Init(CityEventSO _event, List<string> affectedBuildings)
        {
            header.text = _event.eventName;
            description.text = _event.eventDescription;
            effects.text = GetEffects(_event);
            if (affectedBuildings.Count > 0)
            {
                buildings.text = "The following buildings were affected: " + string.Join(",", affectedBuildings);
            }
            else
            {
                buildings.text = "No Buildings affected";
            }

            popupTransform.gameObject.SetActive(true);
        }

        public string GetEffects(CityEventSO _event)
        {
            string effects = "";
            if (_event.globalProgressModifer.time > 0)
            {
                var progress = _event.globalProgressModifer.value;
                var time = _event.globalProgressModifer.time;
                if (progress < 1f)
                {
                    effects += $"City progress slowed down by : {(1f - progress) * 100}% for {time} turns\n";
                }
                else
                {
                    effects += $"City progress enhanced by : {(progress - 1.0f) * 100}% for {time} turns\n";

                }
            }
            if (_event.resourceChange.Count > 0)
            {

                foreach (var resource in _event.resourceChange)
                {
                    if (resource.Value != 0)
                        effects += $"Change in {resource.Key.ToString()}: {resource.Value}\n";
                }
            }
            if (_event.revenueModifier.Count > 0)
            {
                foreach (var mod in _event.revenueModifier)
                {
                    var time = mod.Value.time;
                    var modifer = mod.Value.value;
                    if (mod.Value.value != 0)
                    {
                        if (modifer < 1f)
                        {
                            effects += $"City Revenue from {mod.Key.ToString()} reduced by {(1f - modifer) * 100}% for {time} turns\n";
                        }
                        else
                        {
                            effects += $"City Revenue from {mod.Key.ToString()} increased by {(modifer - 1) * 100}% for {time} turns\n";
                        }
                    }
                }
            }
            if (_event is BuildingEventSO buildingEvent)
            {
                if (buildingEvent.disableDurration > 0)
                {
                    effects += $"Effected buildings are disabled for {buildingEvent.disableDurration} turns\n";
                }
                if (buildingEvent.removeActivePolicy)
                {
                    effects += $"Active policies on effected buildings are removed\n";
                }
                if (buildingEvent.progressModifier.time > 0)
                {
                    var progress = buildingEvent.progressModifier.value;
                    var time = buildingEvent.progressModifier.time;
                    if (buildingEvent.progressModifier.value < 1f)
                    {
                        effects += $"Effected buildings' progress slowed down by : {(1f - progress) * 100}% for {time} turns\n";
                    }
                    else
                    {
                        effects += $"Effected buildings' progress enhanced by : {(progress - 1f) * 100}% for {time} turns\n";
                    }
                }
            }

            return string.IsNullOrEmpty(effects) ? "" : "Effects: \n" + effects;
        }

        public void Hide()
        {
            popupTransform.gameObject.SetActive(false);
        }
    }
}