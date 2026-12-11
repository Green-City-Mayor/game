using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using AYellowpaper.SerializedCollections;
using TaxSystem;

public class TaxManagerUI : MonoBehaviour
{
    [SerializeField] SerializedDictionary<TaxType, TaxSliderUI> taxSliders = new();

    private void Start()
    {
        foreach (var (type, slider) in taxSliders)
        {
            slider.onValueChanged += (float val) => { OnSliderValueChange(type, val); };
            // Issue: on every slider change we will update the internal tax information.
            // But it is not done on startup. So, the code relies on the initial tax value being
            // the same in the code and in the UI editor, otherwise it displays one thing but computes another
            // until the slider is dragged (same for both sliders).
            //
            // To fix it, immediately trigger to get the current value in the UI preset by designers.
            OnSliderValueChange(type, slider.CurrentValue);
        }
    }

    private void OnSliderValueChange(TaxType type, float value)
    {
        // TODO: arguably, what the sliders set is the "base" tax rate, not the "modifier."
        // At this point may even be easier to just have one concept of a rate, not base & modifier.
        TaxManager.Instance.UpdateTaxModifier(type, value);
    }

}
