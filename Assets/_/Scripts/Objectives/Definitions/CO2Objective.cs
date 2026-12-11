using UnityEngine;

namespace GreenCityMayor.Objectives
{
    [CreateAssetMenu(fileName = "new CO2Objective", menuName = "GCM/Objectives/CO2Objective")]
    public class CO2Objective : ComparisionObjectiveDefinition
    {
        public override string ObjectiveName
        {
            get
            {
                return ComparisonType switch
                {
                    ComparisonType.EqualTo => $"Maintain CO2 levels at {TargetValue}%",
                    ComparisonType.GreaterThan => $"Maintain CO2 levels over/at {TargetValue}%",
                    ComparisonType.LessThan => $"Maintain CO2 levels under/at {TargetValue}%",
                    ComparisonType.GreaterThanOrEqual => $"Maintain CO2 levels at or over {TargetValue}%",
                    ComparisonType.LessThanOrEqual => $"Maintain CO2 levels at or under {TargetValue}%",
                    _ => "Unknown",
                };
            }
        }
        public override string StringFormat => "N2";
    }
}