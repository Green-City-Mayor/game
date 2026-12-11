using System;

namespace GreenCityMayor.Objectives
{
    public static class RuntimeObjectiveFactory
    {
        public static RunTimeObjective CreateRuntimeObjective(ObjectiveDefinition objectiveDefinition)
        {
            if (objectiveDefinition == null)
            {
                throw new ArgumentNullException(nameof(objectiveDefinition));
            }

            return objectiveDefinition switch
            {
                ComparisionObjectiveDefinition comparisonDefinition => new RunTimeComparisionObjective(comparisonDefinition),
                BooleanObjectiveDefinition booleanDefinition => new RunTimeBooleanObjective(booleanDefinition),
                CountObjectiveDefinition countDefinition => new RunTimeCountObjective(countDefinition),
                _ => throw new ArgumentOutOfRangeException(nameof(objectiveDefinition), objectiveDefinition.GetType().Name, "Unsupported objective definition type.")
            };
        }
    }
}
