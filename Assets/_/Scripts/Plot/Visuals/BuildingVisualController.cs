using Buildings;
using CityEventSystem;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;
public class BuildingVisualController : MonoBehaviour, IBuildingVisualController
{
    [SerializeField] private bool isAnimating = true;
    private BuildingDamageManager damageManager;
    private BuildingUpgradeManager upgradeManager;
    private void Awake()
    {
        damageManager = GetComponent<BuildingDamageManager>();
        upgradeManager = GetComponent<BuildingUpgradeManager>();
        Assert.IsNotNull(damageManager);
        Assert.IsNotNull(upgradeManager);
    }
    private void Start()
    {
        AnimateBuildUp();
    }
    public void AnimateBuildUp()
    {
        isAnimating = true;
        StopAllCoroutines();
        StartCoroutine(BuildUp());
    }
    private IEnumerator BuildUp()
    {
        for (float t = 0; t < 0.5f; t += Time.deltaTime)
        {
            float k = t / 0.5f;
            transform.localScale = Vector3.one * (1.2f * (1 - (1 - k) * (1 - k)));
            yield return null;
        }
        for (float t = 0; t < 0.1f; t += Time.deltaTime)
        {
            float k = t / 0.1f - 1;
            transform.localScale = Vector3.one * (1.2f - 0.2f * (1 + 2.70158f * k * k * k + 1.70158f * k * k));
            yield return null;
        }
        transform.localScale = Vector3.one;
        isAnimating = false;
    }
    
    //Damage
    public void SetDamage(BuildingDamageType type)
    {
        damageManager.Show(type);
    }
    public void ClearDamage()
    {
        damageManager.Hide();
    }
    //Upgrade
    public void ApplyUpgrade(PolicyProjectSO upgrade)
    {
        upgradeManager.Upgrade(upgrade);
    }
    public void Downgrade(PolicyProjectSO upgrade)
    {
        upgradeManager.Downgrade(upgrade);
    }
}
