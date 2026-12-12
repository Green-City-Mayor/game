using Buildings;
using CityEventSystem;
using CityProject;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Events;
using UnityEngine.EventSystems;

public class PlotController : MonoBehaviour, IPlotController
{
    [Header("Project")]
    [SerializeField] private CityProjectController projectController;
    [SerializeField] private BuildingProjectSO emptyPlotProject;
    [SerializeField] private BuildingProjectSO currentBuilding;

    [Header("Visuals")]
    [SerializeField] private Transform visualAnchor;
    private IConstructionVisual constructionVisual;
    private BuildingVisualController buildingVisualController;

    [Header("Turn Modifiers")]
    [SerializeField] private int disableTime = 0;
    [SerializeField] private TempModifier progressModifier = new(1, 0);

    [Header("Events")]
    [SerializeField] private GameEvent openPlotUIEvent;

    public BuildingProjectSO CurrentBuilding => currentBuilding;
    public IReadOnlyProjectController ProjectController => projectController;
    public bool IsDisabled => disableTime > 0;
    public int DisableTime => disableTime;
    public float ProgressModifier => progressModifier.value;

    //events
    public event UnityAction<PlotController> PlotUpdatedEvent;
    public event UnityAction<int> PlotDisabledEvent;
    public event UnityAction PlotEnableEvent;
    public event UnityAction<BuildingDamageType> PlotDamagedEvent;
    public event UnityAction<BuildingProjectSO> PlotTearedDownEvent;
    public static event UnityAction<PlotController, CityProjectSO> ProjectStarted;

    private void OnEnable()
    {
        projectController.CityProjectCompletedEvent += OnProjectComplete;
        projectController.CityProjectUpdatedEvent += OnProjectUpdated;
    }

    private void OnDisable()
    {
        projectController.CityProjectCompletedEvent -= OnProjectComplete;
        projectController.CityProjectUpdatedEvent -= OnProjectUpdated;
    }

    private void Awake()
    {
        projectController = new(currentBuilding);
        constructionVisual = GetComponent<IConstructionVisual>();
        buildingVisualController = visualAnchor.GetComponentInChildren<BuildingVisualController>();
        Assert.IsNotNull(constructionVisual);
        Assert.IsNotNull(buildingVisualController);
        constructionVisual.SetTransform(visualAnchor);
    }

    //Turn
    public void ExcuteTurn(float progress)
    {
        //if disabled, nothing happens
        if (disableTime > 0)
        {
            disableTime--;
            if (disableTime == 0)
            {
                buildingVisualController.ClearDamage();
                PlotEnableEvent?.Invoke();
            }
            else
            {
                return;
            }
        }
        //update modifier duration
        if (progressModifier.time > 0)
        {
            progressModifier.time -= 1;
            if (progressModifier.time <= 0)
            {
                progressModifier.value = 1f;
            }
        }
        progress = GetProgressRate();
        projectController.Execute(progress);
    }

    //Projects
    public IReadOnlyList<CityProjectSO> Projects()
    {
        var projects = CityProjectManager.Instance.GetPolicies(currentBuilding).ToList();
        foreach (var project in projectController.CompletedProjects)
        {
            projects.Remove(project);
        }
        return projects;
    }
    public bool StartProject(CityProjectSO project)
    {
        if (projectController.ActiveProject != null) return false;
        projectController.StartProject(project);
        CityResources.Instance.UpdateResource(ResourceType.Money, -project.Cost);
        if (project is BuildingProjectSO building)
        {
            visualAnchor.gameObject.SetActive(false);
            constructionVisual.StartProject(building);
        }
        ProjectStarted?.Invoke(this, project);
        return true;
    }
    public void CancelProject()
    {
        if (projectController.ActiveProject == null) return;
        if (projectController.ActiveProject.TimeActive == 0)
        {
            //refund
            if (projectController.ActiveProject.CityProjectSO.Cost != 0)
                CityResources.Instance.UpdateResource(ResourceType.Money, projectController.ActiveProject.CityProjectSO.Cost);
        }
        if (projectController.ActiveProject.CityProjectSO is BuildingProjectSO)
        {
            visualAnchor.gameObject.SetActive(true);
            constructionVisual.ResetAll();
        }
        projectController.CancelProject();
    }
    public void RevertProject(CityProjectSO project)
    {
        projectController.RevertCompletedProject(project);
        if (project is PolicyProjectSO upgrade)
        {
            buildingVisualController.Downgrade(upgrade);
        }
    }
    public void TearDown()
    {
        if (currentBuilding == null) return;
        ClearVisual();
        PlotTearedDownEvent?.Invoke(currentBuilding);
        BuildProject(emptyPlotProject);
    }
    private void ClearVisual()
    {
        for (int i = visualAnchor.childCount - 1; i >= 0; i--)
        {
            GameObject child = visualAnchor.GetChild(i).gameObject;
            Destroy(child);
        }
    }
    private void BuildProject(BuildingProjectSO buildingProject)
    {
        currentBuilding = buildingProject;
        projectController.Init(buildingProject);
        constructionVisual.ResetAll();
        SpawnBuildingVisual(buildingProject);
    }
    private void SpawnBuildingVisual(BuildingProjectSO building)
    {
        currentBuilding = building;
        GameObject buildingGO = Instantiate(
            building.Prefab,
            visualAnchor.position,
            Quaternion.identity,
            visualAnchor
        );
        buildingVisualController = buildingGO.GetComponent<BuildingVisualController>();
        Assert.IsNotNull(buildingVisualController);
    }

    private void OnProjectUpdated(CityProjectInstance project)
    {
        if (project.CityProjectSO is BuildingProjectSO)
        {
            constructionVisual.UpdateProgress(project.CompletionRate());
        }
    }
    private void OnProjectComplete(CityProjectSO project)
    {
        if (project is BuildingProjectSO buildingProject)
        {
            ClearVisual();
            BuildProject(buildingProject);
            visualAnchor.gameObject.SetActive(true);
            return;
        }
        if (project is PolicyProjectSO upgrade)
        {
            buildingVisualController.ApplyUpgrade(upgrade);
            return;
        }
    }

    //Open UI
    public void OnMouseOver()
    {
        if (EventSystem.current.IsPointerOverGameObject()) { return; }
        if (Input.GetMouseButtonDown(1))
        {
            openPlotUIEvent.Raise(this, this);
        }
        
    }
    public void OnMouseExit()
    {
    }

    //Modifiers
    public float GetProgressRate()
    {
        float baseProgess = TurnProgressManager.Instance.ProgressionRate;
        float modifer = progressModifier.time > 0 ? progressModifier.value : 1f;
        return baseProgess * modifer;
    }
    public void ModifyBaseProgress(TempModifier modifier)
    {
        progressModifier.time = modifier.time;
        progressModifier.value = modifier.value;
    }
    public void DisableBuilding(int durration)
    {
        disableTime = durration;
        progressModifier.time = 0;
        PlotDisabledEvent?.Invoke(durration);
    }
    public void DamageBuilding(BuildingDamageType damageType)
    {
        buildingVisualController.SetDamage(damageType);
        PlotDamagedEvent?.Invoke(damageType);
    }

    //UI
    //Detailed Summary
    //Project names and yields
    public Dictionary<string, Dictionary<ResourceType, float>> DetailedSummary()
    {
        Dictionary<string, Dictionary<ResourceType, float>> detailedYields = new();
        foreach (var project in projectController.CompletedProjectInstances)
        {
            detailedYields[project.CityProjectSO.Name] = new(project.Summary());
        }
        if (projectController.ActiveProject != null)
        {
            detailedYields[projectController.ActiveProject.CityProjectSO.Name] = new(projectController.ActiveProject.Summary());
        }

        return detailedYields;
    }

    //Get Buildings Yields
    public Dictionary<ResourceType, float> BuildingYields()
    {
        Dictionary<ResourceType, float> yields = new();
        foreach (var policy in projectController.CompletedProjectInstances)
        {
            foreach (var item in policy.Summary())
            {
                yields[item.Key] += item.Value;
            }
        }
        if (projectController.ActiveProject != null)
        {
            foreach (var item in projectController.ActiveProject.Summary())
            {
                yields[item.Key] += item.Value;
            }
        }
        return yields;
    }

    //Get Single Resource Yield
    public float BuildingYield(ResourceType type)
    {
        float yield = 0f;
        if (type == ResourceType.Money)
        {
            if (projectController.ActiveProject != null)
            {
                yield -= projectController.ActiveProject.CityProjectSO.CostPerTurn;
            }
            foreach (var project in projectController.CompletedProjects)
            {
                yield -= project.CostPerTurn;
            }
            return yield;
        }
        foreach (var policy in projectController.CompletedProjectInstances)
        {
            yield += policy.GetYield(type);

        }
        if (projectController.ActiveProject != null)
        {
            yield += projectController.ActiveProject.GetYield(type);

        }
        return yield;
    }
}
