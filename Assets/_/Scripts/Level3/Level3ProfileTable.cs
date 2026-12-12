using System;
using System.Collections.Generic;
using UnityEngine;

namespace GreenCityMayor.Level3
{
    // Level 3 carbon/ocean effect of each existing project, keyed by asset name.
    // Generated from sim/data/l3_profiles.json by Assets/Editor/Level3Setup.cs; don't edit by hand.
    [CreateAssetMenu(fileName = "Level3Profiles", menuName = "GCM/Level3/Profile Table")]
    public class Level3ProfileTable : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string project;
            // additive
            public float transit;          // transit capacity share at full ridership; ridership = pop / (pop + k)
            public float k = 100000;
            public float active;           // walking/cycling share
            public float ev;               // share of cars that are electric
            public float electrify;        // share of building heat that is electric
            public float cleanCap;         // people's worth of clean electricity
            public float cleanFrac;        // share of demand met by rooftop solar etc.
            public float oceanRecovery;
            public float tourism;
            // multiplicative (1 = no effect)
            public float carMult = 1;
            public float bldDemand = 1;
            public float elecDemand = 1;
            public float ind = 1;
            public float transitIntMult = 1;
            public float runoff = 1;
            public float tourismMult = 1;
            // construction carbon in kt; when !hasEmbodied buildings use embodiedPerMillion x cost
            public bool hasEmbodied;
            public float embodied;
        }

        public List<Entry> entries = new();

        private Dictionary<string, Entry> lookup;

        public Entry Get(string projectName)
        {
            if (lookup == null || lookup.Count != entries.Count)
            {
                // case-insensitive: some asset files differ in case from the object name (Electrificationincentive.asset)
                lookup = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
                foreach (var e in entries) lookup[e.project] = e;
            }
            return lookup.TryGetValue(projectName, out var entry) ? entry : null;
        }

        private void OnValidate() => lookup = null;
    }
}
