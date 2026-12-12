using System.Collections.Generic;
using GreenCityMayor.Level3;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TooltipSystem
{
    public class ResourceTooltipTrigger : TooltipTrigger
    {
        [SerializeField] private ResourceType type;
        [SerializeField] private string stringFormat = "N2";
        [SerializeField] private Color positiveColor = new Color(158, 182, 47);
        [SerializeField] private Color negativeColor = new Color(207, 82, 83);

        public override void OnPointerEnter(PointerEventData eventData)
        {
            SetContent();
            base.OnPointerEnter(eventData);
        }

        protected virtual void SetContent()
        {
            string level3 = EmissionsManager.Instance != null ? EmissionsManager.Instance.TooltipFor(type) : null;
            if (level3 != null)
            {
                content = level3;
                return;
            }
            string _context = "";
            float resouceValue = CityResources.Instance.GetResourceValue(type);
            float startingValue = CityResources.Instance.GetResourceManager(type).StartingValue;
            var resourceColor = resouceValue >= 0 ? positiveColor : negativeColor;
            var baseColor = startingValue >= 0 ? positiveColor : negativeColor;
            Dictionary<string, float> summary = CityResourceBreakdown.Instance.GetTurnResourceBreakdown(type);
            _context += "Breakdown:\n";
            if (type != ResourceType.Money && type != ResourceType.Population)
            {
                _context += $"Starting: {ColorText(baseColor, startingValue.ToString(stringFormat))}\n";
            }
            foreach (var (_key, _value) in summary)
            {
                string key = _key;
                if (key.Length > 20)
                {
                    key = key.Substring(0, 20);
                    key += "... ";
                }
                float value = _value;
                var color = value >= 0 ? positiveColor : negativeColor;
                _context += $"{key}: {ColorText(color, value.ToString(stringFormat))}\n";
            }
            _context += new string('-', 20);
            _context += "\nValue: " + ColorText(resourceColor, resouceValue.ToString(stringFormat));
            content = _context;
        }
        private string ColorText(Color color, string text)
        {
            return $"<color=#{ColorUtility.ToHtmlStringRGBA(color)}>{text}</color>";
        }
    }
}