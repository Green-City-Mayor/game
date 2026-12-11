using UnityEngine;

namespace GreenCityMayor.UI
{
    /// <summary>Alpha values a <see cref="FadingButton"/> fades to.</summary>
    public class FadeSettings : MonoBehaviour
    {
        public float fadeTime = 0.2f;
        public float onHoverAlpha = 0.6f;
        public float onClickAlpha = 0.7f;
    }
}
