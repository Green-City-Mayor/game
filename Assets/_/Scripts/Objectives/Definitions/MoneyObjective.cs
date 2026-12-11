using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GreenCityMayor.Objectives
{
    [CreateAssetMenu(fileName = "new MoneyObjective", menuName = "GCM/Objectives/MoneyObjective")]
    public class MoneyObjective : ComparisionObjectiveDefinition
    {
        public override string ObjectiveName
        {
            get
            {
                return ComparisonType switch
                {
                    ComparisonType.EqualTo => $"Have {TargetValue:C}",
                    ComparisonType.GreaterThan => $"Have more than {TargetValue:C}",
                    ComparisonType.LessThan => $"Have less than {TargetValue:C}",
                    ComparisonType.GreaterThanOrEqual => $"Have at least {TargetValue:C}",
                    ComparisonType.LessThanOrEqual => $"Have at most {TargetValue:C}",
                    _ => "Unknown",
                };
            }
        }
        public override string StringFormat => "$#,##0;-$#,##0;0";
    }
}
