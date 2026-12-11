using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GreenCityMayor.UI
{
    /// <summary>Button that fades its CanvasGroup on hover/press using the values in <see cref="FadeSettings"/>.</summary>
    [RequireComponent(typeof(FadeSettings))]
    [RequireComponent(typeof(CanvasGroup))]
    public class FadingButton : ClickSoundButton
    {
        private FadeSettings config;
        private CanvasGroup group;

        protected override void Awake()
        {
            base.Awake();
            config = GetComponent<FadeSettings>();
            group = GetComponent<CanvasGroup>();
        }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            FadeTo(config.onHoverAlpha);
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            base.OnPointerExit(eventData);
            FadeTo(1f);
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            StopAllCoroutines();
            group.alpha = config.onClickAlpha;
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            StopAllCoroutines();
            group.alpha = 1f;
        }

        private void FadeTo(float target)
        {
            StopAllCoroutines();
            if (isActiveAndEnabled) StartCoroutine(Fade(target));
            else group.alpha = target;
        }

        private IEnumerator Fade(float target)
        {
            float start = group.alpha;
            for (float t = 0f; t < config.fadeTime; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, t / config.fadeTime);
                yield return null;
            }
            group.alpha = target;
        }
    }
}
