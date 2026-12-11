using Buildings;
using CityProject;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public class CityProjectController : IProjectController, IReadOnlyProjectController
{
    [SerializeField] List<CityProjectInstance> completedProjects = new();
    [SerializeField] private CityProjectInstance activeProject = null;

    public IReadOnlyList<CityProjectSO> CompletedProjects => completedProjects.Select(x => x.CityProjectSO).ToList();
    public IReadOnlyList<CityProjectInstance> CompletedProjectInstances => completedProjects;
    public CityProjectInstance ActiveProject => activeProject;

    public event UnityAction<CityProjectSO> CityProjectSetEvent;
    public event UnityAction<CityProjectInstance> CityProjectUpdatedEvent;
    public event UnityAction<CityProjectSO> CityProjectCompletedEvent;
    public event UnityAction<CityProjectSO> CityProjectCanceledEvent;
    public event UnityAction<CityProjectSO> CityProjectRevertedEvent;

    public CityProjectController()
    {
        activeProject = null;
    }
    public CityProjectController(BuildingProjectSO baseProject)
    {
        Init(baseProject);
    }

    public void Init(BuildingProjectSO baseProject)
    {
        ResetAll();
        var proj = new CityProjectInstance(baseProject);
        proj.Complete();
        completedProjects.Add(proj);
    }

    public void StartProject(CityProjectSO projectSO)
    {
        if (activeProject != null)
        {
            Debug.LogError("Trying to start new project when active project is set");
            return;
        }
        activeProject = CityProjectInstanceFactory.Create(projectSO);
        CityProjectSetEvent?.Invoke(projectSO);
    }
    public void Execute(float delta)
    {
        foreach (var project in completedProjects)
        {
            project.PayTurnCost();
        }
        if (activeProject == null) return;
        activeProject.PayTurnCost();
        activeProject.Tick(delta);
        CityProjectUpdatedEvent?.Invoke(activeProject);
        if (activeProject.IsCompleted())
        {
            completedProjects.Add(activeProject);
            CityProjectSO project = activeProject.CityProjectSO;
            activeProject = null;
            CityProjectCompletedEvent.Invoke(project);
        }
    }
    public void CancelProject()
    {
        activeProject.Cancel();
        CityProjectSO project = activeProject.CityProjectSO;
        activeProject = null;
        CityProjectCanceledEvent?.Invoke(project);
    }
    public void RevertCompletedProject(CityProjectSO project)
    {
        for (int i = 0; i < completedProjects.Count; i++)
        {
            var p = completedProjects[i];
            if (p.CityProjectSO == project)
            {
                p.Cancel();
                CityProjectRevertedEvent?.Invoke(project);
                completedProjects.Remove(p);
                return;
            }
        }
        foreach (var p in completedProjects)
        {
        }
    }
    public void ResetAll()
    {
        if (activeProject != null)
        {
            var project = activeProject.CityProjectSO;
            activeProject.Cancel();
            activeProject = null;
            CityProjectCanceledEvent?.Invoke(project);

        }
        foreach (var project in completedProjects)
        {
            project.Cancel();
            CityProjectRevertedEvent?.Invoke(project.CityProjectSO);
        }
        completedProjects.Clear();
    }

}
