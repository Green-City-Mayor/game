using System.Collections;
using System.Collections.Generic;
using TMPro;
using GreenCityMayor.UI;
using UnityEngine;
using UnityEngine.UI;

public class PolicyStateBarUI : MonoBehaviour
{
    [SerializeField] private SlicedFill slider;
    [SerializeField] private TextMeshProUGUI valueText;
    [SerializeField] private int maxValue = 20;
    
    [Header("Formatting")]
    [SerializeField] private string prefix = "";
    [SerializeField] private string stringFormat = "0.0";
    [SerializeField] private Color positiveColor = Color.green;
    [SerializeField] private Color negativeColor = Color.red;
    public void UpdateValue(float value, string suffix = "")
    {
        slider.fillAmount = Mathf.Min(Mathf.Abs(value / maxValue), 1f);
        valueText.text = prefix + value.ToString(stringFormat) + $" {suffix}";
        valueText.color = value >= 0 ? positiveColor : negativeColor;
    }
}
