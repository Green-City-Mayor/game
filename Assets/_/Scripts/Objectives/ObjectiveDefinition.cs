using System;
using UnityEngine;
namespace GreenCityMayor.Objectives
{
    public enum ComparisonType
    {
        EqualTo = 0,
        GreaterThan = 1,
        LessThan = 2,
        GreaterThanOrEqual = 3,
        LessThanOrEqual = 4,
    }

    [Serializable]
    public abstract class ObjectiveDefinition : ScriptableObject
    {
        public virtual string ObjectiveName { get; }
        public virtual string Prefix => "";
        public virtual string Suffix => "";
        public virtual string StringFormat => "N2";

    }
    [Serializable]
    public abstract class BooleanObjectiveDefinition : ObjectiveDefinition
    {
        [SerializeField] protected bool targetValue;
        public bool TargetValue => targetValue;

    }
    [Serializable]
    public abstract class CountObjectiveDefinition : ObjectiveDefinition
    {
        [SerializeField] protected int requiredCount;
        public int RequiredCount => requiredCount;
    }
    [Serializable]
    public abstract class ComparisionObjectiveDefinition : ObjectiveDefinition
    {
        [SerializeField] protected ComparisonType comparisonType;
        [SerializeField] protected float targetValue;
        public ComparisonType ComparisonType => comparisonType;
        public float TargetValue => targetValue;
    }
}