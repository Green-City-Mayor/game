using Buildings;
using CityProject;
using System.Collections.Generic;
using UnityEngine.Events;

public interface IProjectController
{
    IReadOnlyList<CityProjectSO> CompletedProjects { get; }
    CityProjectInstance ActiveProject { get; }
    IReadOnlyList<CityProjectInstance> CompletedProjectInstances { get; }

    void StartProject(CityProjectSO projectSO);
    void CancelProject();
    void Execute(float delta);
    void RevertCompletedProject(CityProjectSO project);
    void ResetAll();
    void Init(BuildingProjectSO baseProject);

    event UnityAction<CityProjectSO> CityProjectSetEvent;
    event UnityAction<CityProjectInstance> CityProjectUpdatedEvent;
    event UnityAction<CityProjectSO> CityProjectCompletedEvent;
    event UnityAction<CityProjectSO> CityProjectCanceledEvent;
    event UnityAction<CityProjectSO> CityProjectRevertedEvent;
}
