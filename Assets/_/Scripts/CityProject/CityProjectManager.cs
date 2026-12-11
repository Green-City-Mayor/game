using System;
using System.Collections.Generic;
using UnityEngine;
using AYellowpaper.SerializedCollections;
using System.Linq;
using Buildings;
using CityProject;

public class CityProjectManager : MonoBehaviour
{
    //Keeps track of default polcies for each building type

    [SerializedDictionary("Building Type", "Polices")]
    [SerializeField] private SerializedDictionary<BuildingProjectSO, List<CityProjectSO>> defaultPolicies = new();
    [field: SerializeField] public BuildingProjectSO[] NonDestructableBuildings { get; private set; }

    public static CityProjectManager Instance { get; private set; }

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
        foreach (var key in defaultPolicies.Keys.ToArray())
        {
            defaultPolicies[key] = defaultPolicies[key].OrderBy(x => x.Cost == 0).ThenBy(x => x.Cost).ThenBy(x => x.CostPerTurn).ToList();
        }
    }

    public IReadOnlyList<CityProjectSO> GetPolicies(BuildingProjectSO building) => defaultPolicies.ContainsKey(building) ? defaultPolicies[building] : new();
}
