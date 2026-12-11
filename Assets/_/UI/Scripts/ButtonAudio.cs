using UnityEngine;

namespace GreenCityMayor.UI
{
    /// <summary>Clips a <see cref="ClickSoundButton"/> plays on hover and on click.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class ButtonAudio : MonoBehaviour
    {
        public AudioClip pressedSound;
        public AudioClip rolloverSound;

        private AudioSource source;

        private void Awake() => source = GetComponent<AudioSource>();

        public void PlayPressedSound() => Play(pressedSound);

        public void PlayRolloverSound() => Play(rolloverSound);

        private void Play(AudioClip clip)
        {
            if (clip == null || source == null) return;
            source.PlayOneShot(clip);
        }
    }
}
