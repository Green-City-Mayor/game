using UnityEngine;

namespace GreenCityMayor.Objectives
{
    [CreateAssetMenu(fileName = "new OceanHealthObjective", menuName = "GCM/Objectives/OceanHealthObjective")]
    public class OceanHealthObjective : ComparisionObjectiveDefinition
    {
        public override string ObjectiveName
        {
            get
            {
                return ComparisonType switch
                {
                    ComparisonType.EqualTo => $"Maintain Ocean Health at {TargetValue}",
                    ComparisonType.GreaterThan => $"Maintain Ocean Health over {TargetValue}",
                    ComparisonType.LessThan => $"Maintain Ocean Health lower {TargetValue}",
                    ComparisonType.GreaterThanOrEqual => $"Maintain Ocean Health at or over {TargetValue}",
                    ComparisonType.LessThanOrEqual => $"Maintain Ocean Health at or lower than {TargetValue}",
                    _ => "Unknown",
                };
            }
        }
        public override string StringFormat => "N0";
    }
}