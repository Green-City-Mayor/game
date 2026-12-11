using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GreenCityMayor.Objectives
{
    [Serializable]
    public abstract class RunTimeObjective
    {
        [SerializeField] private ObjectiveDefinition objectiveDefinition;
        [SerializeField] protected bool isMet = false;

        public ObjectiveDefinition ObjectiveDefinition => objectiveDefinition;
        public virtual string ProgressToText { get; }
        public bool IsMet => isMet;

        public event Action<RunTimeObjective> ObjectiveMetEvent;
        public event Action<RunTimeObjective> ObjectiveUpdatedEvent;

        protected RunTimeObjective(ObjectiveDefinition objectiveDefinition)
        {
            this.objectiveDefinition = objectiveDefinition;
        }

        protected virtual void OnObjectiveMet()
        {
            ObjectiveMetEvent?.Invoke(this);
        }

        protected virtual void OnObjectiveUpdated()
        {
            ObjectiveUpdatedEvent?.Invoke(this);
        }

        protected bool SetIsMet(bool value)
        {
            if (isMet == value)
            {
                return false;
            }

            isMet = value;
            if (isMet)
            {
                OnObjectiveMet();
            }

            return true;
        }
    }
    [Serializable]
    public abstract class RunTimeObjective<T> : RunTimeObjective where T : ObjectiveDefinition
    {
        public new T ObjectiveDefinition => (T)base.ObjectiveDefinition;
        protected RunTimeObjective(T objectiveDefinition) : base(objectiveDefinition)
        {
        }
    }
    [Serializable]
    public class RunTimeComparisionObjective : RunTimeObjective<ComparisionObjectiveDefinition>
    {
        [SerializeField] protected float progress = 0;

        public float Progress => progress;
        public override string ProgressToText => GetProgressText();

        public RunTimeComparisionObjective(ComparisionObjectiveDefinition objectiveDefinition) : base(objectiveDefinition)
        {
        }
        private string GetProgressText()
        {
            string stringFormat = ObjectiveDefinition.StringFormat;
            string prefix = ObjectiveDefinition.Prefix;
            string suffix = ObjectiveDefinition.Suffix;
            return $"{progress.ToString(stringFormat)} / {prefix}{ObjectiveDefinition.TargetValue.ToString(stringFormat)}{suffix}";
        }
        public void SetProgress(float value)
        {
            if (Mathf.Approximately(progress, value))
            {
                return;
            }

            progress = value;
            SetIsMet(ObjectiveComparison.Matches(ObjectiveDefinition.ComparisonType, progress, ObjectiveDefinition.TargetValue));
            OnObjectiveUpdated();
        }
    }

    [Serializable]
    public class RunTimeCountObjective : RunTimeObjective<CountObjectiveDefinition>
    {
        [SerializeField] protected int progress = 0;

        public int Progress => progress;
        public override string ProgressToText => $"{progress} / {ObjectiveDefinition.RequiredCount}";

        public RunTimeCountObjective(CountObjectiveDefinition objectiveDefinition) : base(objectiveDefinition)
        {
        }

        public void AddProgress(int amount)
        {
            if (amount == 0)
            {
                return;
            }

            progress = Mathf.Max(0, progress + amount);
            SetIsMet(progress >= ObjectiveDefinition.RequiredCount);
            OnObjectiveUpdated();
        }

        public void SetProgress(int value)
        {
            int clampedValue = Mathf.Max(0, value);
            if (progress == clampedValue)
            {
                return;
            }

            progress = clampedValue;
            SetIsMet(progress >= ObjectiveDefinition.RequiredCount);
            OnObjectiveUpdated();
        }
    }
    [Serializable]
    public class RunTimeBooleanObjective : RunTimeObjective<BooleanObjectiveDefinition>
    {
        [SerializeField] protected bool progress = false;

        public bool Progress => progress;
        public override string ProgressToText => isMet ? "O" : "X";

        public RunTimeBooleanObjective(BooleanObjectiveDefinition objectiveDefinition) : base(objectiveDefinition)
        {
        }

        public void SetProgress(bool value)
        {
            if (progress == value)
            {
                return;
            }

            progress = value;
            SetIsMet(progress == ObjectiveDefinition.TargetValue);
            OnObjectiveUpdated();
        }
    }
}