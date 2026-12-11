using UnityEngine;

namespace GreenCityMayor.Objectives
{
    [CreateAssetMenu(fileName = "new NetRevenueObjective", menuName = "GCM/Objectives/NetRevenueObjective")]
    public class RevenueObjective : ComparisionObjectiveDefinition
    {
        public override string ObjectiveName
        {
            get
            {
                return ComparisonType switch
                {
                    ComparisonType.EqualTo => $"Grow Net Revenue to {TargetValue:C}",
                    ComparisonType.GreaterThan => $"Grow Net Revenue over {TargetValue:C}",
                    ComparisonType.LessThan => $"Maintain Net Revenue under {TargetValue:C}",
                    ComparisonType.GreaterThanOrEqual => $"Grow Net Revenue to at least {TargetValue:C}",
                    ComparisonType.LessThanOrEqual => $"Maintain Net Revenue at or under {TargetValue:C}",
                    _ => "Unknown",
                };
            }
        }
        public override string StringFormat => "$#,##0;-$#,##0;0";
    }
}