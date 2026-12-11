using Buildings;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityProject
{
    [Serializable]
    public class CityProjectInstance : ICityProjectInstance
    {
        protected float timeActive = 0f;
        protected CityProjectSO cityProjectSO;
        public float TimeActive => timeActive;
        public CityProjectSO CityProjectSO => cityProjectSO;
        public CityProjectInstance(CityProjectSO cityProjectSO)
        {
            this.cityProjectSO = cityProjectSO;
        }
        public virtual void Tick(float tickDelta)
        {
            if (IsCompleted())
            {
                Debug.LogError("Updated completed CityProjectInstance");
                return;
            }
            timeActive += tickDelta;
            if (IsCompleted())
            {
                Complete();
            }
        }
        public virtual void PayTurnCost()
        {
            if (!IsCompleted() || cityProjectSO.CostPerTurn == 0) return;
            CityResources.Instance.UpdateResource(ResourceType.Money, -cityProjectSO.CostPerTurn);
        }
        public virtual bool IsCompleted()
        {
            return TimeActive >= CityProjectSO.TurnsRequired;
        }
        public int TurnsRemaining(float progressModifier = 1f)
        {
            return Mathf.Max(0, Mathf.CeilToInt((cityProjectSO.TurnsRequired - TimeActive) / progressModifier));
        }
        public int TurnsRequired(float progressModifier = 1f)
        {
            return Mathf.CeilToInt(cityProjectSO.TurnsRequired / progressModifier);
        }
        public float CompletionRate()
        {
            return Mathf.Clamp01(TimeActive / cityProjectSO.TurnsRequired);
        }
        public virtual void Complete()
        {
            timeActive = cityProjectSO.TurnsRequired;
            foreach (var key in cityProjectSO.Yields.Keys)
            {
                CityResources.Instance.UpdateResource(key, cityProjectSO.Yields[key]);
            }
        }
        public virtual void Cancel()
        {
            if (IsCompleted())
            {
                foreach (var key in cityProjectSO.Yields.Keys)
                {
                    CityResources.Instance.UpdateResource(key, -cityProjectSO.Yields[key]);
                }
                timeActive = 0f;
            }
        }
        public virtual IReadOnlyDictionary<ResourceType, float> Summary()
        {

            if (IsCompleted())
            {
                var summary = new Dictionary<ResourceType, float>
            {
                { ResourceType.Money, -cityProjectSO.CostPerTurn },
                { ResourceType.CO2, cityProjectSO.Yields.GetValueOrDefault(ResourceType.CO2) },
                {
                    ResourceType.ResidentialHappiness,
                    cityProjectSO.Yields.GetValueOrDefault(ResourceType.ResidentialHappiness)
                },
                {
                    ResourceType.BusinessHappiness,
                    cityProjectSO.Yields.GetValueOrDefault(ResourceType.BusinessHappiness)
                },
                {
                    ResourceType.Awareness,
                    cityProjectSO.Yields.GetValueOrDefault(ResourceType.Awareness)
                }
            };
                return summary;
            }
            if (cityProjectSO.CostPerTurn != 0)
            {
                return new Dictionary<ResourceType, float> { { ResourceType.Money, -cityProjectSO.CostPerTurn } };
            }
            return new Dictionary<ResourceType, float>();
        }
        public virtual float GetYield(ResourceType type)
        {
            float yield = 0;
            if (IsCompleted())
            {
                yield += cityProjectSO.Yields.GetValueOrDefault(type);
            }
            return yield;
        }
    }
}