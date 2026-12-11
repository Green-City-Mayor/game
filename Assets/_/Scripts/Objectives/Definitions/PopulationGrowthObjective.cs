using UnityEngine;

namespace GreenCityMayor.Objectives
{
    [CreateAssetMenu(fileName = "new PopulationGrowthObjective", menuName = "GCM/Objectives/PopulationGrowthObjective")]
    public class PopulationGrowthObjective : ComparisionObjectiveDefinition
    {
        public override string ObjectiveName
        {
            get
            {
                return ComparisonType switch
                {
                    ComparisonType.EqualTo => $"Maintain Population growth at {TargetValue}",
                    ComparisonType.GreaterThan => $"Keep Population growth over {TargetValue}",
                    ComparisonType.LessThan => $"Keep Population growth lower than {TargetValue}",
                    ComparisonType.GreaterThanOrEqual => $"Keep Population growth at or over {TargetValue}",
                    ComparisonType.LessThanOrEqual => $"Keep Population growth at or lower than {TargetValue}",
                    _ => "Unknown",
                };
            }
        }
        public override string StringFormat => "N0";
    }
}