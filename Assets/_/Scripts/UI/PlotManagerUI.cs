using Buildings;
using CityProject;
using System;
using UnityEngine;
using UnityEngine.Assertions;

public class PlotManagerUI : MonoBehaviour
{
    [SerializeField] private ProgressBar policyProgress;
    [SerializeField] private Transform disableProgress;
    private IPlotController plot;
    private void Start()
    {
        plot = GetComponentInParent<IPlotController>();
        Assert.IsNotNull(plot);
        plot.ProjectController.CityProjectCanceledEvent += OnProjectCancel;
        plot.ProjectController.CityProjectSetEvent += OnProjectSet;
        plot.ProjectController.CityProjectCompletedEvent += OnProjectComplete;
        plot.ProjectController.CityProjectUpdatedEvent += OnProjectUpdated;
        plot.PlotDisabledEvent += OnPlotDisable;
        plot.PlotEnableEvent += OnPlotEnable;
        policyProgress.ResetProgress();
        policyProgress.gameObject.SetActive(false);
        disableProgress.gameObject.SetActive(false);
    }


    private void OnDestroy()
    {
        plot.ProjectController.CityProjectCanceledEvent -= OnProjectCancel;
        plot.ProjectController.CityProjectSetEvent -= OnProjectSet;
        plot.ProjectController.CityProjectCompletedEvent -= OnProjectComplete;
    }

    private void OnPlotEnable()
    {
        disableProgress.gameObject.SetActive(false);
        CityProjectInstance activeProject = plot.ProjectController.ActiveProject;
        if (activeProject == null) { return; }
        policyProgress.Init(activeProject.CompletionRate(), activeProject.TurnsRemaining(plot.GetProgressRate()).ToString());
    }

    private void OnPlotDisable(int _)
    {
        policyProgress.ResetProgress();
        disableProgress.gameObject.SetActive(true);
    }

    public void OnProjectSet(CityProjectSO _)
    {
        policyProgress.Init(0, plot.ProjectController.ActiveProject.TurnsRemaining(plot.GetProgressRate()).ToString());
    }
    public void OnProjectCancel(CityProjectSO _)
    {
        policyProgress.ResetProgress();
    }
    public void OnProjectComplete(CityProjectSO _)
    {
        policyProgress.UpdateProgress(1f, "");
    }
    private void OnProjectUpdated(CityProjectInstance project)
    {
        policyProgress.UpdateProgress(project.CompletionRate(), project.TurnsRemaining(plot.GetProgressRate()).ToString());
    }
    public void OnTurnStart()
    {
        if (plot == null || plot.IsDisabled) { return; }
        //if (building.ActivePolicy == null) { return; }
    }
}
