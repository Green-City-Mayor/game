using System;
using UnityEngine;
using UnityEngine.Events;
using AYellowpaper.SerializedCollections;
using System.Collections.Generic;


/// <summary>
///   <para>Incharge on storing and update tax values for each type of tax</para>
/// </summary>
namespace TaxSystem
{
    public enum TaxType { Resident = 0, Business = 1 }

    public class TaxManager : MonoBehaviour
    {
        [SerializeField] private SerializedDictionary<TaxType, Tax> taxes = new();

        public Dictionary<TaxType, Tax> Taxes => taxes;

        //Events
        public UnityAction<TaxType> taxUpdateEvent;

        public static TaxManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
            if (taxes == null || taxes.Count == 0)
            {
                taxes = new();
                foreach (TaxType type in Enum.GetValues(typeof(TaxType)))
                {
                    taxes[type] = new Tax();
                }
            }
        }
        public Tax GetTax(TaxType type) => taxes[type];

        public void UpdateTaxRate(TaxType taxType, float amount)
        {
            taxes[taxType].UpdateBaseTaxRate(amount);
            taxUpdateEvent?.Invoke(taxType);
        }
        public void UpdateTaxModifier(TaxType taxType, float amount)
        {
            taxes[taxType].UpdateTaxModifier(amount);
            taxUpdateEvent?.Invoke(taxType);
        }
    }

    [Serializable]
    public class Tax
    {
        [SerializeField] private float baseTaxRate;
        [SerializeField] private float taxModifier;
        public float TaxRate => baseTaxRate;
        public float TaxModifier => taxModifier;
        public float TaxValue => baseTaxRate * taxModifier;

        public Tax(float baseTaxRate = 1f, float taxModifier = 1f)
        {
            this.baseTaxRate = baseTaxRate;
            this.taxModifier = taxModifier;
        }
        public void UpdateBaseTaxRate(float amount)
        {
            baseTaxRate = amount;
        }
        public void UpdateTaxModifier(float amount)
        {
            taxModifier = amount;
        }
    }
}
