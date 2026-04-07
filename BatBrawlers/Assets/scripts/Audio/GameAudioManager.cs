using UnityEngine;

public class GameAudioManager : MonoBehaviour
{
    public static GameAudioManager Instance { get; private set; }

    [Header("Refs")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource localSfxSource;

    [Header("Music")]
    [SerializeField] private AudioClip gameplayMusic;
    [SerializeField][Range(0f, 1f)] private float musicVolume = 0.6f;
    [SerializeField] private bool playMusicOnStart = true;

    [Header("Local Clips")]
    [SerializeField] private AudioClip roundEndClip;
    [SerializeField][Range(0f, 1f)] private float localSfxVolume = 1f;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (playMusicOnStart)
            PlayMusic();
    }

    public void PlayMusic()
    {
        if (musicSource == null || gameplayMusic == null)
            return;

        if (musicSource.clip == gameplayMusic && musicSource.isPlaying)
            return;

        musicSource.clip = gameplayMusic;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource == null)
            return;

        musicSource.Stop();
    }

    public void PlayRoundEnd()
    {
        if (localSfxSource == null || roundEndClip == null)
            return;

        localSfxSource.PlayOneShot(roundEndClip, localSfxVolume);
    }
}