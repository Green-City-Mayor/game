using System;
using UnityEngine;
using System.Collections.Generic;
using AYellowpaper.SerializedCollections;
using Buildings;
using System.Linq;

namespace CityProject
{
    [Serializable]
    public class PolicyProjectInstance : CityProjectInstance
    {
        /*
        Class that keeps track of the progress of an Active policy
        Constructor takes in a PolicySO object
        Values update each turn
        */
        public SerializedDictionary<ResourceType, float> accumulatedValues = new();
        public SerializedDictionary<ResourceType, float> AccumulatedValues => accumulatedValues;


        public PolicyProjectInstance(PolicyProjectSO policyProject) : base(policyProject)
        {
            foreach (ResourceType type in cityProjectSO.Yields.Keys)
            {
                AccumulatedValues.Add(type, 0);
            }
        }

        public override void Tick(float tickDelta = 1f)
        {
            if (IsCompleted())
            {
                Debug.LogError("Updated completed CityProjectInstance");
                return;
            }
            timeActive += tickDelta;
            if (IsCompleted())
            {
                foreach (var item in accumulatedValues)
                {
                    CityResources.Instance.UpdateResource(item.Key, -item.Value);
                    CityResources.Instance.UpdateResource(item.Key, cityProjectSO.Yields[item.Key]);
                }
                accumulatedValues.Clear();
            }
            else
            {
                foreach (ResourceType type in cityProjectSO.Yields.Keys)
                {
                    float oldValue = accumulatedValues[type];
                    float newValue = cityProjectSO.Yields[type] * CompletionRate();
                    float delta = newValue - oldValue;
                    AccumulatedValues[type] = newValue;
                    CityResources.Instance.UpdateResource(type, delta);
                }
            }
        }
        public override void PayTurnCost()
        {
            if (cityProjectSO.CostPerTurn == 0) return;
            CityResources.Instance.UpdateResource(ResourceType.Money, -cityProjectSO.CostPerTurn);
        }
        public override void Cancel()
        {
            if (IsCompleted())
            {
                foreach (var yield in cityProjectSO.Yields)
                {
                    CityResources.Instance.UpdateResource(yield.Key, -yield.Value);
                }
            }
            else
            {
                foreach (ResourceType type in AccumulatedValues.Keys)
                {
                    CityResources.Instance.UpdateResource(type, -AccumulatedValues[type]);
                }
                accumulatedValues.Clear();
            }
        }

        //Returns a dict of the resources the policy has generated so far
        public override IReadOnlyDictionary<ResourceType, float> Summary()
        {
            if (IsCompleted())
            {
                var summary = new Dictionary<ResourceType, float>();
                foreach (var yield in cityProjectSO.Yields)
                {
                    summary[yield.Key] = yield.Value;
                }
                summary[ResourceType.Money] = -cityProjectSO.CostPerTurn * TurnsRequired();
                return summary;
            }
            else
            {

                var summary = new Dictionary<ResourceType, float>(AccumulatedValues)
                {
                    [ResourceType.Money] = -cityProjectSO.CostPerTurn
                };
                return summary;
            }
        }
        public override float GetYield(ResourceType type)
        {
            if (IsCompleted())
            {
                return base.GetYield(type);
            }
            return accumulatedValues.GetValueOrDefault(type);
        }
    }
}