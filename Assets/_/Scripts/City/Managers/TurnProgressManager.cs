using CityEventSystem;
using System.ComponentModel;
using UnityEngine;

/// <summary>Keeps track of how much progress turns will provide for policies. Singleton</summary>
public class TurnProgressManager : MonoBehaviour
{
    [SerializeField] private float baseProgressionRate = 1f;
    [SerializeField] private TempModifier progressModifier = new();
    public static TurnProgressManager Instance { get; private set; }

    [Header("Debug")]
    [SerializeField] private float cachedAwareness = 0f;
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>Gets the progression rate.</summary>
    /// <returns>base progression rate * modifiers<br /></returns>
    public float ProgressionRate => (baseProgressionRate + (cachedAwareness / 100)) * progressModifier.value;
    public void AddTempModifier(TempModifier modifier)
    {
        progressModifier = new TempModifier(modifier);
    }
    public void OnNewTurnStart()
    {
        cachedAwareness = CityResources.Instance.GetResourceValue(ResourceType.Awareness);
    }
    public void BeforeTurnEnd()
    {
        if (progressModifier.time > 0)
        {
            progressModifier.time -= 1;
            if (progressModifier.time <= 0)
            {
                progressModifier.value = 1f;
            }
        }
    }
}
