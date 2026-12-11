using AYellowpaper.SerializedCollections;
using CityEventSystem;
using UnityEngine;

public class BuildingDamageManager : MonoBehaviour
{
    [SerializeField] Transform baseVisual;
    [SerializeField] Transform baseDamageVisual;
    [SerializeField] private SerializedDictionary<BuildingDamageType, Transform> visuals = new();

    private BuildingDamageType currentDamage = BuildingDamageType.None;

    public void Show(BuildingDamageType type)
    {
        if (baseVisual == null || baseDamageVisual == null) { return; }
        currentDamage = type;
        if (type == BuildingDamageType.None) { return; }
        baseVisual.gameObject.SetActive(false);
        baseDamageVisual.gameObject.SetActive(true);
        if (visuals.ContainsKey(type)) { visuals[type].gameObject.SetActive(true); }
    }

    public void Hide()
    {
        if (baseVisual == null || baseDamageVisual == null) { return; }
        baseVisual.gameObject.SetActive(true);
        baseDamageVisual.gameObject.SetActive(false);
        if (visuals.ContainsKey(currentDamage))
        {
            visuals[currentDamage].gameObject.SetActive(false);
        }
        currentDamage = BuildingDamageType.None;
    }
}
