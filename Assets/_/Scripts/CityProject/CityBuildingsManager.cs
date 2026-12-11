using Buildings;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CityBuildingsManager : MonoBehaviour
{
    [SerializeField] private int teardownCost = 3000000;
    [SerializeField] private List<BuildingProjectSO> buildBuildings = new();
    private List<PlotController> plots = new();

    public int TeardownCost => teardownCost;
    public IReadOnlyList<PlotController> Plots => plots;
    private void Awake()
    {
        plots = FindObjectsByType<PlotController>(FindObjectsSortMode.None).ToList();
    }
    public bool CanBuildBuilding(BuildingProjectSO buildingProjectSO)
    {
        if (buildingProjectSO == null) { return false; }
        return !BuildingExists(buildingProjectSO) && !BuildingInProgress(buildingProjectSO);
    }
    private bool BuildingExists(BuildingProjectSO buildingProject)
    {
        return plots.Any(x => x.CurrentBuilding == buildingProject);
    }
    private bool BuildingInProgress(BuildingProjectSO buildingProject)
    {
        return plots.Any(x => x.ProjectController.ActiveProject != null && x.ProjectController.ActiveProject.CityProjectSO == buildingProject);
    }
    public bool IsBuildBuilding(BuildingProjectSO buildingProject)
    {
        return buildBuildings.Contains(buildingProject);
    }
}
