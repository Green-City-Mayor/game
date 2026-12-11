using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class TaxSliderUI : MonoBehaviour
{

    [SerializeField] private Slider slider;
    [SerializeField] private TextMeshProUGUI sliderText;
    public UnityAction<float> onValueChanged;
    public float CurrentValue => slider.value;

    void Start()
    {
        slider.onValueChanged.AddListener(OnSliderChange);
        OnSliderChange(slider.value); // Initialize the text with the current value
    }

    private void OnSliderChange(float v)
    {
        float rounded = Mathf.RoundToInt(v * 10) / 10f;
        slider.value = rounded;
        onValueChanged?.Invoke(rounded);
        sliderText.text = rounded.ToString("P");
    }
}
