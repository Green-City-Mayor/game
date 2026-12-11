using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GreenCityMayor.UI
{
    /// <summary>Keeps a TMP label in sync with a slider's value.</summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class SliderValueLabel : MonoBehaviour
    {
#pragma warning disable 649
        [SerializeField] private Slider slider;
#pragma warning restore 649

        public string Suffix;
        public bool WholeNumber = true;

        private TextMeshProUGUI label;

        private void Awake() => label = GetComponent<TextMeshProUGUI>();

        private void OnEnable()
        {
            if (slider == null) return;
            slider.onValueChanged.AddListener(Show);
            Show(slider.value);
        }

        private void OnDisable()
        {
            if (slider != null) slider.onValueChanged.RemoveListener(Show);
        }

        private void Show(float value)
        {
            label.text = WholeNumber ? $"{(int)value}{Suffix}" : $"{value:0.##}{Suffix}";
        }
    }
}
