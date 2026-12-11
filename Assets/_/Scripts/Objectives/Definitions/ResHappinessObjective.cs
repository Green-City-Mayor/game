using UnityEngine;

namespace GreenCityMayor.Objectives
{
    [CreateAssetMenu(fileName = "new ResHappinessObjective", menuName = "GCM/Objectives/ResHappinessObjective")]

    public class ResHappinessObjective : ComparisionObjectiveDefinition
    {
        public override string ObjectiveName
        {
            get
            {
                return ComparisonType switch
                {
                    ComparisonType.EqualTo => $"Maintain Residential Happiness at {TargetValue}",
                    ComparisonType.GreaterThan => $"Keep Residential Happiness over {TargetValue}",
                    ComparisonType.LessThan => $"Keep Resident Residential lower {TargetValue}",
                    ComparisonType.GreaterThanOrEqual => $"Keep Residential Happiness at or over {TargetValue}",
                    ComparisonType.LessThanOrEqual => $"Keep Residential Happiness at or lower than {TargetValue}",
                    _ => "Unknown",
                };
            }
        }
        public override string StringFormat => "N2";
    }
}