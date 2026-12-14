using UnityEngine;

namespace GreenCityMayor.Objectives
{
    // Compares any ResourceType against a target (ObjectivesManager handles it for every resource).
    // Used by Level 3 for CarbonBudget / MarineHealth; the older per-resource objective classes are unchanged.
    [CreateAssetMenu(fileName = "new ResourceObjective", menuName = "GCM/Objectives/ResourceObjective")]
    public class ResourceObjective : ComparisionObjectiveDefinition
    {
        [SerializeField] private ResourceType resource;
        [Tooltip("{0} is replaced by the target value")]
        [SerializeField] private string text = "{0}";
        [SerializeField] private string stringFormat = "N0";

        public ResourceType Resource => resource;
        public override string ObjectiveName => string.Format(text, TargetValue.ToString(StringFormat));
        public override string StringFormat => stringFormat;

        public void Configure(ResourceType resource, ComparisonType comparison, float target, string text, string format = "N0")
        {
            this.resource = resource;
            comparisonType = comparison;
            targetValue = target;
            this.text = text;
            stringFormat = format;
        }
    }
}
