using UnityEngine;
using UnityEngine.Audio;

public class SoundMixerManager : MonoBehaviour
{
    [SerializeField] private AudioMixer audioMixer;

    public void SetMasterVolume(float level) => SetGroup("MasterVolume", level);
    public void SetSFXVolume(float level) => SetGroup("SFXVolume", level);
    public void SetMusicVolume(float level) => SetGroup("MusicVolume", level);

    // Sliders send a linear 0..1 gain; the mixer's exposed parameters are in decibels.
    private void SetGroup(string exposedParameter, float gain) =>
        audioMixer.SetFloat(exposedParameter, 20f * Mathf.Log10(gain));
}
