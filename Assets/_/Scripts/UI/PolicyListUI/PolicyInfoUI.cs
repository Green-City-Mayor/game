using AYellowpaper.SerializedCollections;
using Buildings;
using CityProject;
using GreenCityMayor.Level3;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PolicyInfoUI : MonoBehaviour
{
    [SerializeField] private PolicyListManager policyList;
    [SerializeField] private TextMeshProUGUI policyNameText;
    [SerializeField] private TextMeshProUGUI policyDescriptionText;
    //[SerializeField] private TextMeshProUGUI policyStatsText;
    [SerializeField] SerializedDictionary<ResourceType, PolicyStateBarUI> statsSlider;
    [SerializeField] private TextMeshProUGUI activateButtonText;
    [SerializeField] private Button activateButton;

    private CityProjectSO currentPolicy;

    public void Init(CityProjectSO policySO, float progressRate, bool activatable, bool interactable = true)
    {
        if (policySO == null)
        {
            currentPolicy = null;
            policyNameText.text = "";
            policyDescriptionText.text = "Select a policy to see details.";
            activateButton.onClick.RemoveAllListeners();
            activateButton.gameObject.SetActive(false);
            return;
        }
        currentPolicy = policySO;
        policyNameText.text = policySO.Name;
        FormatDescription(policySO, progressRate);
        activateButton.onClick.RemoveAllListeners();
        activateButton.gameObject.SetActive(interactable);
        if (activatable)
        {
            activateButton.onClick.AddListener(delegate { policyList.OnPolicySetActive(currentPolicy); });
            activateButton.interactable = interactable;
            activateButtonText.text = "Start";
        }
        else
        {
            activateButton.onClick.AddListener(delegate { policyList.OnPolicyCancel(currentPolicy); });
            activateButton.interactable = interactable;
            activateButtonText.text = "Cancel";
        }
    }
    private void FormatDescription(CityProjectSO policy, float progressRate)
    {
        policyDescriptionText.text = $"{policy.Description}\n";
        if (policy.Cost != 0)
        {
            policyDescriptionText.text += $"{(policy.Cost > 0 ? "Cost" : "Earn")}: {Mathf.Abs(policy.Cost).ToString("c0")}\n";
        }
        if (policy.CostPerTurn != 0)
        {
            policyDescriptionText.text += $"{(policy.CostPerTurn > 0 ? "Cost" : "Earn")}: {Mathf.Abs(policy.CostPerTurn).ToString("c0")}/turn\n";
        }
        policyDescriptionText.text += $"Time Required: {policy.CalculateTimeRequired(progressRate)}\n";
        if (policy.Unlocks.Count > 0)
        {
            string unlocksString = "";
            foreach (var unlock in policy.Unlocks)
            {
                unlocksString += unlock.name + ", ";
            }
            policyDescriptionText.text += $"Unlocks: {unlocksString.TrimEnd(',', ' ')}\n";
        }
        if (EmissionsManager.Instance != null)
        {
            policyDescriptionText.text += EmissionsManager.Instance.Describe(policy);
        }

        foreach (var entry in statsSlider)
        {
            float value = GetPolicyStat(entry.Key);
            if (value == 0) { entry.Value.gameObject.SetActive(false); continue; }
            entry.Value.UpdateValue(value);
            entry.Value.gameObject.SetActive(true);
        }
    }

    private float GetPolicyStat(ResourceType resourceType)
    {
        switch (resourceType)
        {
            case ResourceType.Money:
                return currentPolicy.Cost != 0 ? currentPolicy.Cost : currentPolicy.CostPerTurn;

            default:
                // Level 3 has no CO2/OceanHealth resource: hide those bars rather than show yields that do nothing.
                if (EmissionsManager.Instance != null && !CityResources.Instance.HasResource(resourceType)) return 0;
                return currentPolicy.Yields.GetValueOrDefault(resourceType);
        }
    }
}
