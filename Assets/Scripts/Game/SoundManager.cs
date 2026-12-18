using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Audio Source")]
    public AudioSource sfxSource;

    [Header("Sound Clips")]
    public AudioClip collectClip;
    public AudioClip correctBinClip;
    public AudioClip wrongBinClip;
    public AudioClip lifeLostClip;
    public AudioClip levelCompleteClip;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();
    }

    public void PlayCollect() => Play(collectClip);
    public void PlayCorrectBin() => Play(correctBinClip);
    public void PlayWrongBin() => Play(wrongBinClip);
    public void PlayLifeLost() => Play(lifeLostClip);
    public void PlayLevelComplete() => Play(levelCompleteClip);

    private void Play(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
            sfxSource.PlayOneShot(clip);
    }
}
