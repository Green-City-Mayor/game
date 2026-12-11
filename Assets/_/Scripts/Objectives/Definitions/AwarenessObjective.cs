using UnityEngine;

namespace GreenCityMayor.Objectives
{
    [CreateAssetMenu(fileName = "new AwarenessObjective", menuName = "GCM/Objectives/AwarenessObjective")]
    public class AwarenessObjective : CountObjectiveDefinition
    {
        public override string ObjectiveName
        {
            get
            {
                return $"Raise Awareness to {requiredCount}";
            }
        }
        public override string StringFormat => "N2";
    }
}