using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using CityProject;
using UnityEngine.Assertions;
using Buildings;

public class PolicyListManager : MonoBehaviour
{
    private CityBuildingsManager buildingsManager;

    [Header("Policy")]
    public TextMeshProUGUI headerText;
    public Transform policyContainer;

    [Header("Active/Available Policies")]
    public ActivePolicyUI activePolicy;
    public GameObject availablePolicyPrefab;

    [Header("Completed Policies")]
    public GameObject completedPolicyPrefab;

    public PolicyInfoUI policyInfo;

    public Button tearDownButton;

    [Header("Sound Effects")]
    public AudioSource policyStartedSound;

    private PlotController plot;

    private void Awake()
    {
        buildingsManager = FindFirstObjectByType<CityBuildingsManager>();
        Assert.IsNotNull(buildingsManager);
        var text = tearDownButton.GetComponentInChildren<TextMeshProUGUI>();
        if (text == null) { return; }
        text.text = $"Teardown ({buildingsManager.TeardownCost.ToString("C")})";
    }

    private void OnEnable()
    {
        tearDownButton.onClick.AddListener(TearDownBuilding);
    }
    private void OnDisable()
    {
        tearDownButton.onClick.RemoveAllListeners();
        plot = null;
    }
    public void Init(Component _, object value)
    {
        if (value is PlotController plot)
        {
            gameObject.SetActive(true);
            if (plot == null) { return; }

            this.plot = plot;
            string header = $"{plot.CurrentBuilding.Name} Policies";
            if (plot.IsDisabled)
            {
                header += $"\n(Disabled for {plot.DisableTime} turns)";
            }
            else if (plot.GetProgressRate() != 1f)
            {
                header += $"\n(Production Speed: {Mathf.RoundToInt(plot.GetProgressRate() * 100)}%)";
            }
            headerText.text = header;
            tearDownButton.gameObject.SetActive(!CityProjectManager.Instance.NonDestructableBuildings.Contains(plot.CurrentBuilding));
            EnableActivePolicyList();
            EnableTeardownButton();
        }
    }
    public void EnableActivePolicyList()
    {
        ClearPolicyList();
        UpdateActivePolicy(plot.ProjectController.ActiveProject);
        var policySOs = plot.Projects()
            .Where(x => x != null
                    && (x is not BuildingProjectSO buildingProject || buildingsManager.CanBuildBuilding(buildingProject)))
            .ToList();
        if (plot.ProjectController.ActiveProject != null)
        {
            policySOs.Remove(plot.ProjectController.ActiveProject.CityProjectSO);
        }
        policySOs = policySOs.ToList();
        UpdatePolicyList(policySOs, availablePolicyPrefab);
        if (plot.CurrentBuilding.TurnsRequired != 0)
        {

            OnPolicySelect(plot.CurrentBuilding, false);
        }
        else if (plot.ProjectController.ActiveProject != null)
        {
            OnPolicySelect(plot.ProjectController.ActiveProject.CityProjectSO, false);
        }
        else if (policySOs.Count > 0)
        {
            OnPolicySelect(policySOs[0], true);
        }
        else
        {
            ClearPolicyInfo();
        }

    }

    public void EnableCompletedPolicyList()
    {
        ClearPolicyList();
        UpdateActivePolicy(null);
        IReadOnlyList<CityProjectSO> completedProjects = plot.ProjectController.CompletedProjects;
        UpdatePolicyList(completedProjects.Where(x => x != plot.CurrentBuilding && x != plot.ProjectController.ActiveProject?.CityProjectSO).ToList(), completedPolicyPrefab);
        if (plot.ProjectController.CompletedProjects.Count > 0)
        {
            OnPolicySelect(plot.ProjectController.CompletedProjects[0], false);
        }
    }

    private void UpdateActivePolicy(CityProjectInstance policy)
    {
        if (policy == null)
        {
            activePolicy.gameObject.SetActive(false);
        }
        else
        {
            activePolicy.Init(policy, plot.GetProgressRate());
            activePolicy.gameObject.SetActive(true);
        }
    }
    private void UpdatePolicyList(IReadOnlyList<CityProjectSO> policies, GameObject prefab)
    {
        for (int i = 0; i < policies.Count; i++)
        {
            var index = i;
            var policy = policies[i];
            GameObject policyListElementGO = Instantiate(prefab, policyContainer);

            PolicyListButtonUI policyListButton = policyListElementGO.GetComponent<PolicyListButtonUI>();
            policyListButton.Init(policy.Name, policy.CalculateTimeRequired(plot.GetProgressRate()));
            Button buttonComponent = policyListButton.GetComponent<Button>();
            if (buttonComponent == null)
            {
                Debug.LogError("Button component not found in the PolicyListButton prefab");
                return;
            }
            buttonComponent.onClick.AddListener(delegate { OnPolicySelect(policy, prefab == availablePolicyPrefab && !plot.IsDisabled); });
        }
    }

    public void ClearPolicyList()
    {
        var buttons = policyContainer.GetComponentsInChildren<Button>();
        for (int i = 1; i < policyContainer.childCount; i++)
        {
            Destroy(policyContainer.GetChild(i).gameObject);
        }
    }

    public void OnPolicySelect(CityProjectSO policy, bool isActivatable)
    {
        //Debug.Log($"Policy {policy.Name} selected");
        float currentAmount = CityResources.Instance.GetResourceValue(ResourceType.Money);
        bool interactable = false;
        if (plot.ProjectController.ActiveProject != null && plot.ProjectController.ActiveProject.CityProjectSO == policy)
        {
            interactable = !plot.IsDisabled;
        }
        else
        {
            interactable = (currentAmount - policy.Cost) >= 0 && !plot.IsDisabled;
        }
        policyInfo.Init(policy, plot.GetProgressRate(), isActivatable, interactable);
    }

    private void ClearPolicyInfo()
    {
        policyInfo.Init(null, 1f, false, false);
    }

    public void OnPolicySetActive(CityProjectSO policy)
    {
        if (plot == null) { return; }
        if (plot.ProjectController.ActiveProject != null)
        {
            Debug.Log($"Building {plot.name} has active policy {plot.ProjectController.ActiveProject}");
            return;
        }
        Debug.Log($"Policy {policy.Name} activated");
        plot.StartProject(policy);
        UpdateActivePolicy(plot.ProjectController.ActiveProject);
        ClearPolicyList();
        EnableActivePolicyList();
        if (policyStartedSound) policyStartedSound.Play();
        EnableTeardownButton();
    }
    public void OnPolicyCancel(CityProjectSO policy)
    {
        if (plot == null) { return; }
        if (plot.ProjectController.ActiveProject != null && plot.ProjectController.ActiveProject.CityProjectSO == policy)
        {
            Debug.Log($"Policy {policy.Name} cancelled");
            plot.CancelProject();
            ClearPolicyList();
            EnableActivePolicyList();
        }
        else if (plot.ProjectController.CompletedProjects.Contains(policy))
        {
            Debug.Log($"Policy {policy.Name} cancelled");
            plot.RevertProject(policy);
            ClearPolicyList();
            EnableCompletedPolicyList();
        }
        EnableTeardownButton();
    }
    private void TearDownBuilding()
    {
        if (plot == null) { return; }

        CityResources.Instance.UpdateResource(ResourceType.Money, -buildingsManager.TeardownCost);
        plot.TearDown();
        plot = null;
        gameObject.SetActive(false);
    }
    private void EnableTeardownButton()
    {
        if (plot == null) { return; }
        tearDownButton.interactable = CityResources.Instance.GetResourceValue(ResourceType.Money) >= buildingsManager.TeardownCost;
    }
}
