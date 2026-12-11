using UnityEngine;

namespace GreenCityMayor.Objectives
{
    [CreateAssetMenu(fileName = "new BusHappinessObjective", menuName = "GCM/Objectives/BusHappinessObjective")]
    public class BusHappinessObjective : ComparisionObjectiveDefinition
    {
        public override string ObjectiveName
        {
            get
            {
                return ComparisonType switch
                {
                    ComparisonType.EqualTo => $"Maintain Business Happiness at {TargetValue}",
                    ComparisonType.GreaterThan => $"Keep Business Happiness over {TargetValue}",
                    ComparisonType.LessThan => $"Keep Business Happiness lower {TargetValue}",
                    ComparisonType.GreaterThanOrEqual => $"Keep Business Happiness at or over {TargetValue}",
                    ComparisonType.LessThanOrEqual => $"Keep Business Happiness at or lower than {TargetValue}",
                    _ => "Unknown",
                };
            }
        }
        public override string StringFormat => "N2";
    }
}