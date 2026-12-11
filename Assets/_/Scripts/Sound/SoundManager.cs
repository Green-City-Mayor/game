using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager instance;
    [SerializeField] private AudioSource soundObject;

    private void Awake()
    {
        if (instance == null) instance = this;
    }

    public void PlaySoundClip(AudioClip clip, Transform at, float volume)
    {
        var source = Instantiate(soundObject, at.position, Quaternion.identity);
        source.clip = clip;
        source.volume = volume;
        source.Play();
        Destroy(source.gameObject, clip.length);
    }
}
