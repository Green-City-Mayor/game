using CityProject;
using System.Collections.Generic;
using UnityEngine;

namespace Buildings
{
    [CreateAssetMenu(fileName = "New Building Policy", menuName = "CityProjectSO/Building")]

    public class BuildingProjectSO : CityProjectSO
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private List<ConstructionPhase> constructionPhases = new();
        public GameObject Prefab => prefab;
        public IReadOnlyList<ConstructionPhase> ConstructionPhases => constructionPhases;
    }
    [System.Serializable]
    public class ConstructionPhase
    {
        [Range(0f, 1f)]
        public float startProgress;

        public GameObject prefab;
    }
}