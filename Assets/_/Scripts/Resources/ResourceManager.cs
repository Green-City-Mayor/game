using AYellowpaper.SerializedCollections;
using System.Linq;
using UnityEngine;

[System.Serializable]
public class ResourceManager
{
    [SerializeField] private float baseValue = 0f;
    [SerializeField] private float multiplier = 1f;
    private float startingValue;
    [SerializeField] private SerializedDictionary<string, float> modifiers = new();

    // some modifiers may scale differently with population than everything else
    // not as clean as having a Modifier class but will do until we know what kind of logic we will want.
    [SerializeField] private SerializedDictionary<string, float> modifierMultipliers = new();
    public SerializedDictionary<string, float> Modifiers => modifiers;
    public float StartingValue => startingValue;
    public float BaseValue => baseValue;
    public ResourceManager(float baseValue)
    {
        this.baseValue = baseValue;
        startingValue = baseValue;
    }

    /// <summary>Gets the value: base value + sum of all modifiers.</summary>
    /// <returns>
    ///   <br />
    /// </returns>
    public float GetValue()
    {
        //return multiplier * (baseValue + modifiers.Values.Sum());

        float total = baseValue * multiplier;
        foreach (var kvp in modifiers)
        {
            string key = kvp.Key;
            float value = kvp.Value;
            float effectiveMultiplier = modifierMultipliers.ContainsKey(key) ? modifierMultipliers[key] : multiplier;
            total += value * effectiveMultiplier;
        }
        return total;
        
    }
    /// <summary>Adds the specified amount to Resource Manager</summary>
    /// <param name="amount">The amount.</param>
    public void Add(float amount)
    {
        baseValue += amount;
    }

    public void SetModifierMultiplier(string key, float mult)
    {
        // no need to check if modifiers contains the key; we can set it early during the startup process
        modifierMultipliers[key] = mult;
    }

    public void UpdateMultiplier(float multiplier)
    {
        this.multiplier = multiplier;
    }

    /// <summary>
    ///   <para>
    /// Add/Updates a modifier acting on a resource (Additive).
    /// </para>
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    public void UpdateModifier(string key, float value)
    {
        if (!modifiers.ContainsKey(key))
        {
            modifiers.Add(key, value);
            return;
        }
        modifiers[key] = value;

    }
    /// <summary>Removes a modifier.</summary>
    /// <param name="key">The key.</param>
    public void RemoveModifier(string key)
    {
        if (!modifiers.ContainsKey(key)) { return; }
        modifiers.Remove(key);
    }
}