using CityEventSystem;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CityEventExecutor : MonoBehaviour
{
    private List<IPlotController> buildings;
    private CityEventUI eventUI;
    private CityEventSO currentEvent = null;
    private List<string> affectedBuildings = new();
    private void Start()
    {
        buildings = FindObjectsOfType<MonoBehaviour>().Where(x => x is IPlotController).Cast<IPlotController>().ToList();
        eventUI = FindAnyObjectByType<CityEventUI>();
    }

    public void ExecuteEvent(CityEventSO eventSO)
    {
        Debug.Log("Executing: " + eventSO.eventName);
        currentEvent = eventSO;
        affectedBuildings.Clear();
        foreach (var (key, value) in eventSO.resourceChange)
        {
            if (value == 0) { continue; }
            if (key == ResourceType.Money)
            {
                //avoid bankrupting the player
                float deduction = value;
                float amount = CityResources.Instance.GetResourceValue(ResourceType.Money);
                float minMoney = 0;
                if (amount - deduction < minMoney)
                {
                    deduction = minMoney + amount;
                }
                CityResources.Instance.UpdateResource(key, deduction);
                continue;

            }
            CityResources.Instance.UpdateResource(key, value);
        }
        foreach (var (key, value) in eventSO.revenueModifier)
        {
            if (value.time <= 0) { continue; }
            RevenueManager.Instance.AddTempModifier(key, value);
        }
        if (eventSO.globalProgressModifer.time > 0)
        {
            TurnProgressManager.Instance.AddTempModifier(eventSO.globalProgressModifer);
        }
        if (eventSO is BuildingEventSO BuildingEvent)
        {
            StartCoroutine(ExecuteBuildingEvent(BuildingEvent));
        }
        else
        {
            ShowPopup();
        }
    }

    private IEnumerator ExecuteBuildingEvent(BuildingEventSO eventSO)
    {
        List<IPlotController> validBuildings = GetBuildings(eventSO);
        if (validBuildings.Count > 0)
        {
            if (eventSO.animationPrefab != null)
                yield return StartCoroutine(PlayAnimation(eventSO, validBuildings));
            affectedBuildings = validBuildings.Select(x => x.CurrentBuilding.Name).ToList();
            ApplyBuildingEffects(eventSO, validBuildings);
            yield return new WaitForSeconds(1f);
        }
        ShowPopup();
    }

    private void ApplyBuildingEffects(BuildingEventSO eventSO, List<IPlotController> effectedBuildings)
    {

        foreach (var building in effectedBuildings)
        {
            if (eventSO.removeActivePolicy && building.ProjectController.ActiveProject != null)
            {
                building.CancelProject();
            }
            if (eventSO.removeCompletedPolicy && building.ProjectController.CompletedProjects.Count > 0)
            {
                var policy = building.ProjectController.CompletedProjects.OrderBy(x => Random.value).Take(1);
                building.RevertProject(policy.First());
            }
            if (eventSO.disableDurration > 0 && !building.IsDisabled)
            {
                building.DisableBuilding(eventSO.disableDurration);
                building.DamageBuilding(eventSO.damageType);
            }
            if (eventSO.progressModifier.time > 0 && eventSO.progressModifier.value != 1f && building.ProgressModifier == 1f)
            {
                building.ModifyBaseProgress(eventSO.progressModifier);
            }
        }
    }

    private IEnumerator PlayAnimation(BuildingEventSO eventSO, List<IPlotController> effectedBuildings)
    {
        //Zoom out camera
        if (eventSO.animateOnBuilding)
        {
            foreach (var building in effectedBuildings)
            {
                Instantiate(eventSO.animationPrefab, building.transform.position, Quaternion.identity);
            }
        }
        else
        {
            Instantiate(eventSO.animationPrefab, Vector3.zero, Quaternion.identity);
        }
        yield return new WaitForSeconds(3f);
    }

    private List<IPlotController> GetBuildings(BuildingEventSO eventSO)
    {
        var validBuildings = buildings.Where(x => ValidateBuilding(eventSO, x))
                                           .ToList();
        var effectedBuildings = validBuildings.OrderBy(x => Random.value)
                                              .Take(Random.Range(1, Mathf.Min(validBuildings.Count, eventSO.maxBuildings + 1)))
                                              .ToList();
        return effectedBuildings;
    }
    private bool ValidateBuilding(BuildingEventSO eventSO, IPlotController building)
    {
        if (eventSO.targetBuildings.Count == 0 || eventSO.targetBuildings.Contains(building.CurrentBuilding))
        {
            if (eventSO.removeCompletedPolicy && building.ProjectController.CompletedProjects.Count > 0)
            {
                return true;
            }
            if (eventSO.removeActivePolicy && building.ProjectController.ActiveProject != null)
            {
                return true;
            }
            if (eventSO.disableDurration > 0 && !building.IsDisabled)
            {
                return true;
            }
            if (eventSO.progressModifier.time > 0 && eventSO.progressModifier.value != 1f && building.ProgressModifier == 1f)
            {
                return true;
            }
        }

        return false;
    }

    public void ShowPopup()
    {
        if (eventUI != null)
        {
            eventUI.Init(currentEvent, affectedBuildings);
        }
    }
}
