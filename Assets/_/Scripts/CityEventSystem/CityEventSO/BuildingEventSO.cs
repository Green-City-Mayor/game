using Buildings;
using System.Collections.Generic;
using UnityEngine;

namespace CityEventSystem
{
    [CreateAssetMenu(menuName = "CityEvents/BuildingEvent")]
    public class BuildingEventSO : CityEventSO
    {
        [Header("Building Effects")]
        [Tooltip("If empty, all buildings will be targeted")]
        public List<BuildingProjectSO> targetBuildings;
        public int maxBuildings = 1;
        public TempModifier progressModifier;
        public int disableDurration;
        public bool removeActivePolicy;
        public bool removeCompletedPolicy;
        public BuildingDamageType damageType;
        [Header("Animation")]
        public GameObject animationPrefab; // Prefab containing the animation/effect
        public bool animateOnBuilding; // Does the animation play on a building?
    }
}