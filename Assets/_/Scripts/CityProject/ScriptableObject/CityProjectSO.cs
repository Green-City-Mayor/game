using AYellowpaper.SerializedCollections;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityProject
{
    public abstract class CityProjectSO : ScriptableObject, ICityProject
    {
        [SerializeField] protected string displayName;
        [SerializeField, TextArea] protected string description;
        [SerializeField] protected int turns;
        [SerializeField] protected int cost;
        [SerializeField] protected int costPerTurn;
        [SerializeField] protected SerializedDictionary<ResourceType, int> yields = new();
        [SerializeField] protected List<CityProjectSO> unlocks = new();

        //Base SO for Policy Objects
        public string Name => displayName;
        public string Description => description;
        public int TurnsRequired => turns;
        public int Cost => cost;
        public int CostPerTurn => costPerTurn;
        public IReadOnlyDictionary<ResourceType, int> Yields => yields;
        public IReadOnlyList<CityProjectSO> Unlocks => unlocks;
        public int CalculateTimeRequired(float timeModifier = 1f)
        {
            return Mathf.CeilToInt(TurnsRequired / timeModifier);
        }

        public virtual void Init(string name, string description="", int turns=1, int cost=0, int costPerTurn=0)
        {
            this.displayName = name;
            this.description = description;
            this.turns = turns;
            this.cost = cost;
            this.costPerTurn = costPerTurn;
        }
        public virtual void UpdateYields(Dictionary<ResourceType, int> yields)
        {
            this.yields = new(yields);
        }
        public virtual void UpdateUnlocks(IReadOnlyList<CityProjectSO> unlocks)
        {
            this.unlocks = new(unlocks);
        }
    }
}