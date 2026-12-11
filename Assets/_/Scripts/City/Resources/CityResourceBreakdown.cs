using CityProject;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CityResourceBreakdown : MonoBehaviour
{
    private List<PlotController> plots;

    public static CityResourceBreakdown Instance;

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
        plots = FindObjectsOfType<PlotController>().ToList();
    }


    /// <summary>Get Active Policies and Modifiers Effecting a Resource</summary>
    /// <param name="type">The Resource type.</param>
    /// <returns>
    ///   <br />
    /// </returns>
    public Dictionary<string, float> GetTurnResourceBreakdown(ResourceType type)
    {
        if (type == ResourceType.Population) { return GetTurnPopulationBreakdown(); }
        if (type == ResourceType.Money) { return GetRevenueBreakdown(); }
        Dictionary<string, float> breakdown = new();
        foreach (PlotController plot in plots)
        {
            float value = plot.BuildingYield(type);
            if (value == 0)
            {
                continue;
            }
            breakdown[plot.CurrentBuilding.Name] = value;
        }
        foreach (var modifier in CityResources.Instance.GetResourceModifiers(type))
        {
            breakdown[modifier.Key] = modifier.Value;
        }
        return breakdown;
    }
    private Dictionary<string, float> GetRevenueBreakdown()
    {
        Dictionary<string, float> breakdown = new();
        breakdown["Taxes"] = RevenueManager.Instance.CalculateRevenue();
        foreach (PlotController plot in plots)
        {
            float value = plot.BuildingYield(ResourceType.Money);
            if (value == 0)
            {
                continue;
            }
            breakdown[plot.CurrentBuilding.Name] = value;
        }
        foreach (var modifier in CityResources.Instance.GetResourceModifiers(ResourceType.Money))
        {
            breakdown[modifier.Key] = modifier.Value;
        }
        float netRevenue = breakdown.Sum(x => x.Value);
        breakdown["Net Revenue"] = netRevenue;
        breakdown["Projected"] = CityResources.Instance.GetResourceValue(ResourceType.Money) + netRevenue;
        return breakdown;
    }
    private Dictionary<string, float> GetTurnPopulationBreakdown()
    {
        float incomingPop = PopulationManager.Instance.CalculatePopulationGrowth();
        Dictionary<string, float> breakdown = new()
        {
            { "Incoming", incomingPop },
            {"Projected", CityResources.Instance.GetResourceValue(ResourceType.Population) + incomingPop }
        };
        return breakdown;
    }

    /// <summary>
    ///   <para>
    /// Get Active Policies and Modifiers Effecting all Resources</para>
    /// </summary>
    /// <returns>
    ///   <br />
    /// </returns>
    public Dictionary<string, Dictionary<ResourceType, float>> GetTurnBreakdown()
    {
        Dictionary<string, Dictionary<ResourceType, float>> breakdown = new();
        foreach (PlotController plot in plots)
        {
            CityProjectInstance activeProject = plot.ProjectController.ActiveProject;
            if (activeProject == null) { continue; }
            IReadOnlyDictionary<ResourceType, float> summary = activeProject.Summary();
            breakdown[plot.CurrentBuilding.name] = new(summary);
        }
        //Modifiers
        breakdown["Other"] = new();
        foreach (var (type, resource) in CityResources.Instance.Resources)
        {
            breakdown["Other"][type] = resource.Modifiers.Values.Sum();
        }
        return breakdown;
    }

    /// <summary>
    ///   <para>
    /// Gets detailed breakdown for a resource: Completed Policies, Modifiers and Active Policies</para>
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>
    ///   <br />
    /// </returns>
    public Dictionary<string, float> GetResourceBreakdown(ResourceType type)
    {
        //Building Name: amount for resource
        Dictionary<string, float> breakdown = new();
        foreach (var modifier in CityResources.Instance.GetResourceModifiers(type))
        {
            breakdown[modifier.Key] = modifier.Value;
        }
        if (type != ResourceType.Population)
        {
            foreach (var building in plots)
            {
                if (building == null) continue;
                float value = building.BuildingYield(type);
                if (value != 0f)
                {
                    breakdown[building.CurrentBuilding.name] += value;
                }
            }
        }
        return breakdown;
    }

    public float GetTurnIncome()
    {
        float income = RevenueManager.Instance.CalculateRevenue();
        foreach (var building in plots)
        {
            CityProjectInstance activeProject = building.ProjectController.ActiveProject;
            if (activeProject != null)
            {
                income += -activeProject.CityProjectSO.CostPerTurn;
            }
            foreach (var policy in building.ProjectController.CompletedProjects)
            {
                income += -policy.CostPerTurn;
            }
        }

        return income;
    }

}
