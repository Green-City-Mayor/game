using UnityEngine;
namespace GreenCityMayor.Objectives
{
    internal static class ObjectiveComparison
    {
        public static bool Matches(ComparisonType comparisonType, float currentValue, float targetValue)
        {
            return comparisonType switch
            {
                ComparisonType.EqualTo => Mathf.Approximately(currentValue, targetValue),
                ComparisonType.GreaterThan => currentValue > targetValue,
                ComparisonType.LessThan => currentValue < targetValue,
                ComparisonType.GreaterThanOrEqual => currentValue > targetValue || Mathf.Approximately(currentValue, targetValue),
                ComparisonType.LessThanOrEqual => currentValue < targetValue || Mathf.Approximately(currentValue, targetValue),
                _ => false,
            };
        }

        public static bool Matches(ComparisonType comparisonType, int currentValue, int targetValue)
        {
            return comparisonType switch
            {
                ComparisonType.EqualTo => currentValue == targetValue,
                ComparisonType.GreaterThan => currentValue > targetValue,
                ComparisonType.LessThan => currentValue < targetValue,
                ComparisonType.GreaterThanOrEqual => currentValue > targetValue || Mathf.Approximately(currentValue, targetValue),
                ComparisonType.LessThanOrEqual => currentValue < targetValue || Mathf.Approximately(currentValue, targetValue),
                _ => false,
            };
        }
    }
}