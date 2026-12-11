using AYellowpaper.SerializedCollections;
using Buildings;
using CityEventSystem;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BuildingUpgradeManager : MonoBehaviour
{
    [SerializeField] private SerializedDictionary<PolicyProjectSO, Transform> upgrades;
    private List<PolicyProjectSO> enabledUpgrades = new();    
    public void Upgrade(PolicyProjectSO upgrade)
    {
        if (upgrades.ContainsKey(upgrade))
        {
            upgrades[upgrade].gameObject.SetActive(true);
            enabledUpgrades.Add(upgrade);
        }
    }
    public void Downgrade(PolicyProjectSO upgrade)
    {
        if (enabledUpgrades.Contains(upgrade))
        {
            upgrades[upgrade].gameObject.SetActive(false);
            enabledUpgrades.Remove(upgrade);
        }
    }
    public void ShowAll()
    {
        foreach (var upgrade in enabledUpgrades)
        {
            upgrades[upgrade].gameObject.SetActive(true);
        }
    }
    public void HideAll()
    {
        foreach (var upgrade in enabledUpgrades)
        {
            upgrades[upgrade].gameObject.SetActive(false);
        }
    }
    public void ClearAll()
    {
        foreach (var upgrade in enabledUpgrades)
        {
            upgrades[upgrade].gameObject.SetActive(false);
        }
        enabledUpgrades.Clear();
    }
}
