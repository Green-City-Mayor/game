using System;
using UnityEngine;
using AYellowpaper.SerializedCollections;
using System.Collections.Generic;
using UnityEngine.InputSystem;


namespace TaxSystem
{
    public class TaxHappinessManager : MonoBehaviour
    {
        [SerializeField] private SerializedDictionary<TaxType, HappinessYield> happinessYields = new();



        // Tax contribution to happiness.
        [SerializeField] private float TAX_HAPPINESS_COEFF = 33.3333333f;

        [Header("Debug Purpose Only")]
        [SerializeField] private SerializedDictionary<TaxType, float> taxHappiness = new();

        private void Start()
        {
            TaxManager.Instance.taxUpdateEvent += OnTaxValueChanged;
            taxHappiness = new();

            var taxes = TaxManager.Instance.Taxes;
            foreach (var (key, tax) in taxes)
            {
                float happiness = CalculateTaxHappiness(tax, key);
                taxHappiness[key] = happiness;
                ResourceType type = TaxToResource[key];
                string modifierKey = TaxToName[key];
                CityResources.Instance.UpdateResourceModifier(type, modifierKey, happiness);

                // fix the multiplier for taxes to be always 1.0 so that as the city approaches capacity,
                // unhapiness from taxes does not change.
                CityResources.Instance.SetResourceModifierMultiplier(type, modifierKey, 1f);
            }
        }
        private void OnDestroy()
        {
            TaxManager.Instance.taxUpdateEvent -= OnTaxValueChanged;
        }
        private float CalculateTaxHappiness(Tax tax, TaxType type)
        {
            //TODO Rework this later
            if (tax == null) { return 0; }
            if (!happinessYields.ContainsKey(type)) { return 0; }

            return -TAX_HAPPINESS_COEFF * tax.TaxValue;
            /*float value = tax.TaxValue;
            if (value < 1f)
            {
                float range = 0.5f - 1f;
                float percent = Mathf.Clamp01((value - 1f) / range);
                return percent * happinessYields[type].maxValue;
            }
            else if (value > 1f)
            {
                float range = 2f - 1f; //max - min
                float percent = Mathf.Clamp01((value - 1f) / range);
                return percent * happinessYields[type].minValue;

            }
            return happinessYields[type].neturalValue;*/
        }

        private void OnTaxValueChanged(TaxType type)
        {
            float happiness = CalculateTaxHappiness(TaxManager.Instance.GetTax(type),
                                                    type);
            taxHappiness[type] = happiness;
            string modifierKey = TaxToName[type];
            CityResources.Instance.UpdateResourceModifier(TaxToResource[type], modifierKey, happiness);
        }
        private Dictionary<TaxType, ResourceType> TaxToResource = new()
        {
            {TaxType.Business, ResourceType.BusinessHappiness },
            {TaxType.Resident, ResourceType.ResidentialHappiness },
        };
        private Dictionary<TaxType, string> TaxToName = new()
        {
            {TaxType.Business, "Business Tax"},
            {TaxType.Resident, "Resident Tax" },
        };
    }

    [Serializable]
    public class HappinessYield
    {
        public int minValue;
        public int neturalValue;
        public int maxValue;
    }
}