using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GreenCityMayor.UI
{
    /// <summary>Button that plays the optional <see cref="ButtonAudio"/> on the same object.</summary>
    public class ClickSoundButton : Button
    {
        private ButtonAudio sounds;
        private bool justReleased;

        protected override void Awake()
        {
            base.Awake();
            sounds = GetComponent<ButtonAudio>();
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (sounds != null && IsInteractable()) sounds.PlayPressedSound();
            base.OnPointerClick(eventData);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            justReleased = true;
            base.OnPointerUp(eventData);
        }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            // Releasing a press re-sends Enter; only a genuine hover should make the rollover sound.
            if (!justReleased && sounds != null && IsInteractable()) sounds.PlayRolloverSound();
            justReleased = false;
            base.OnPointerEnter(eventData);
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            justReleased = false;
            base.OnPointerExit(eventData);
        }
    }
}
