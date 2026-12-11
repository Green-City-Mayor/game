using Buildings;
using CityEventSystem;
using CityProject;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public interface IPlotController
{
    GameObject gameObject { get; }
    Transform transform { get; }
    BuildingProjectSO CurrentBuilding { get; }
    int DisableTime { get; }
    bool IsDisabled { get; }
    float ProgressModifier { get; }
    IReadOnlyProjectController ProjectController { get; }

    //Turn
    void ExcuteTurn(float progress);

    //Project
    bool StartProject(CityProjectSO project);
    void TearDown();
    void CancelProject();
    void RevertProject(CityProjectSO project);
    IReadOnlyList<CityProjectSO> Projects();
    
    // Modifiers
    void ModifyBaseProgress(TempModifier modifier);
    void DamageBuilding(BuildingDamageType damageType);
    void DisableBuilding(int durration);
    float GetProgressRate();
    
    //UI
    Dictionary<string, Dictionary<ResourceType, float>> DetailedSummary();
    Dictionary<ResourceType, float> BuildingYields();
    float BuildingYield(ResourceType type);

    //Event
    event UnityAction<int> PlotDisabledEvent;
    event UnityAction PlotEnableEvent;
}