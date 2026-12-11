using UnityEngine;

namespace GreenCityMayor.Objectives
{
    [CreateAssetMenu(fileName = "new PopulationObjective", menuName = "GCM/Objectives/PopulationObjective")]
    public class PopulationObjective : ComparisionObjectiveDefinition
    {
        public override string ObjectiveName
        {
            get
            {
                return ComparisonType switch
                {
                    ComparisonType.EqualTo => $"Grow City Population to {TargetValue}",
                    ComparisonType.GreaterThan => $"Grow City Population over {TargetValue}",
                    ComparisonType.LessThan => $"Keep City Population lower than {TargetValue}",
                    ComparisonType.GreaterThanOrEqual => $"Grow City Population to at least {TargetValue}",
                    ComparisonType.LessThanOrEqual => $"Keep City Population at or lower than {TargetValue}",
                    _ => "Unknown",
                };
            }
        }
        public override string StringFormat => "N0";
    }
}