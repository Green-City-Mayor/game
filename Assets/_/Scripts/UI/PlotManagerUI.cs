using Buildings;
using CityProject;
using System;
using UnityEngine;
using UnityEngine.Assertions;

public class PlotManagerUI : MonoBehaviour
{
    private const float BadgeHeightPadding = 4f;
    private const float FallbackBadgeHeight = 25f;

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
        PlaceBadgesAboveBuilding();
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
        PlaceBadgesAboveBuilding();
        policyProgress.Init(activeProject.CompletionRate(), activeProject.TurnsRemaining(plot.GetProgressRate()).ToString());
    }

    private void OnPlotDisable(int _)
    {
        policyProgress.ResetProgress();
        PlaceBadgesAboveBuilding();
        disableProgress.gameObject.SetActive(true);
    }

    public void OnProjectSet(CityProjectSO _)
    {
        PlaceBadgesAboveBuilding();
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

    // Skin-baked buildings can be taller than the old fixed badge height, so keep
    // the turn counter just above the plot's visible mesh instead of inside it.
    private void PlaceBadgesAboveBuilding()
    {
        float height = FallbackBadgeHeight;
        Renderer[] renderers = plot.transform.GetComponentsInChildren<Renderer>();
        if (renderers != null && renderers.Length > 0)
        {
            float top = float.NegativeInfinity;
            bool any = false;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || !renderer.enabled) { continue; }
                float y = renderer.bounds.max.y;
                if (!any || y > top)
                {
                    top = y;
                    any = true;
                }
            }
            if (any)
            {
                Vector3 localTop = transform.InverseTransformPoint(new Vector3(transform.position.x, top, transform.position.z));
                height = Mathf.Max(FallbackBadgeHeight, localTop.y + BadgeHeightPadding);
            }
        }

        SetBadgeHeight(policyProgress != null ? policyProgress.transform : null, height);
        SetBadgeHeight(disableProgress, height);
    }

    private static void SetBadgeHeight(Transform badge, float height)
    {
        if (badge == null) { return; }
        if (badge is RectTransform rect)
        {
            Vector2 pos = rect.anchoredPosition;
            pos.y = height;
            rect.anchoredPosition = pos;
            return;
        }
        Vector3 local = badge.localPosition;
        local.y = height;
        badge.localPosition = local;
    }
}
