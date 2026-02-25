using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    [Header("Audio Source")]
    [SerializeField] private AudioSource sfxSource;

    [Header("SFX Clips")]
    [SerializeField] private AudioClip placeBlockSfx;
    [SerializeField] private AudioClip clearLineSfx;
    [SerializeField] private AudioClip gameOverSfx;
    [SerializeField] private AudioClip buttonClickSfx;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (sfxSource == null)
            sfxSource = GetComponent<AudioSource>();
    }

    public void PlayPlaceBlock() => Play(placeBlockSfx);
    public void PlayClearLine() => Play(clearLineSfx);
    public void PlayGameOver() => Play(gameOverSfx);
    public void PlayButtonClick() => Play(buttonClickSfx);

    private void Play(AudioClip clip)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip);
    }
}