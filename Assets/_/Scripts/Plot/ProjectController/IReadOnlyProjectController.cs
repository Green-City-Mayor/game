using CityProject;
using System.Collections.Generic;
using UnityEngine.Events;

public interface IReadOnlyProjectController
{
    CityProjectInstance ActiveProject { get; }
    IReadOnlyList<CityProjectSO> CompletedProjects { get; }
    IReadOnlyList<CityProjectInstance> CompletedProjectInstances { get; }

    event UnityAction<CityProjectSO> CityProjectSetEvent;
    event UnityAction<CityProjectInstance> CityProjectUpdatedEvent;
    event UnityAction<CityProjectSO> CityProjectCanceledEvent;
    event UnityAction<CityProjectSO> CityProjectCompletedEvent;
}