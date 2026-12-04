using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Music Tracks")]
    [SerializeField] private AudioClip mainMenuTheme;
    [SerializeField] private AudioClip combatTheme;
    [SerializeField] private AudioClip lowPrideTheme;
    [SerializeField] private AudioClip mediumPrideTheme;
    [SerializeField] private AudioClip highPrideTheme;
    [SerializeField] private AudioClip heartbrokenTheme;

    [Header("Music Settings")]
    [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.6f;
    [SerializeField] private float crossfadeDuration = 0.75f;
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string combatSceneName = "Combat";
    [SerializeField] private string gameOverSceneName = "GameOver";

    [Header("Sound Effects")]
    [SerializeField] private AudioClip textScrollSFX;
    [Range(0f, 1f)] [SerializeField] private float textScrollVolume = 0.35f;
    [SerializeField] private AudioClip attackEnemySFX;
    [SerializeField] private AudioClip hitByEnemySFX;
    [SerializeField] private AudioClip projectileVolleySFX;
    [Range(0f, 1f)] [SerializeField] private float projectileVolleyVolume = 0.55f;

    private Coroutine fadeCoroutine;
    private bool isMusicPaused;
    private bool suppressCombatMusic;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (StoryManager.Instance != null)
            StoryManager.Instance.OnStatsChanged += RefreshMusicForCurrentState;
    }

    private void Start()
    {
        if (StoryManager.Instance != null)
        {
            StoryManager.Instance.OnStatsChanged -= RefreshMusicForCurrentState;
            StoryManager.Instance.OnStatsChanged += RefreshMusicForCurrentState;
        }

        RefreshMusicForCurrentState();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (StoryManager.Instance != null)
            StoryManager.Instance.OnStatsChanged -= RefreshMusicForCurrentState;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        suppressCombatMusic = false;
        isMusicPaused = false;
        RefreshMusicForCurrentState();
    }

    public void RefreshMusicForCurrentState()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        if (sceneName == mainMenuSceneName)
        {
            PlayMusic(mainMenuTheme);
            return;
        }

        if (sceneName == combatSceneName)
        {
            if (!suppressCombatMusic)
                PlayMusic(combatTheme);
            return;
        }

        if (sceneName == gameOverSceneName)
        {
            return;
        }

        AudioClip desiredTrack = lowPrideTheme;

        if (StoryManager.Instance != null)
        {
            PrideTier tier = StoryManager.Instance.GetPrideTier();
            desiredTrack = tier switch
            {
                PrideTier.Heartbroken => heartbrokenTheme,
                PrideTier.Low => lowPrideTheme,
                PrideTier.Medium => mediumPrideTheme,
                PrideTier.High => highPrideTheme,
                _ => lowPrideTheme
            };
        }

        PlayMusic(desiredTrack);
    }

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null || musicSource == null) return;
        if (musicSource.clip == clip && musicSource.isPlaying) return;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(CrossfadeMusicRoutine(clip));
    }

    private IEnumerator CrossfadeMusicRoutine(AudioClip newClip)
    {
        float halfDuration = crossfadeDuration * 0.5f;

        if (musicSource.isPlaying && halfDuration > 0f)
        {
            float startVol = musicSource.volume;
            float elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(startVol, 0f, elapsed / halfDuration);
                yield return null;
            }
        }

        musicSource.clip = newClip;
        musicSource.volume = isMusicPaused ? musicVolume : 0f;
        musicSource.Play();

        if (isMusicPaused)
        {
            musicSource.Pause();
            fadeCoroutine = null;
            yield break;
        }

        if (halfDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(0f, musicVolume, elapsed / halfDuration);
                yield return null;
            }
        }

        musicSource.volume = musicVolume;
        fadeCoroutine = null;
    }

    public void PauseMusic()
    {
        isMusicPaused = true;
        if (musicSource != null && musicSource.isPlaying)
            musicSource.Pause();
    }

    public void ResumeMusic()
    {
        isMusicPaused = false;
        if (musicSource != null && musicSource.clip != null && !musicSource.isPlaying)
            musicSource.UnPause();
    }

    public void StopMusic()
    {
        isMusicPaused = false;
        if (SceneManager.GetActiveScene().name == combatSceneName)
            suppressCombatMusic = true;

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        if (musicSource != null)
            musicSource.Stop();
    }

    // --- Sound Effects ---
    public void PlayTextScroll()
    {
        if (textScrollSFX == null || sfxSource == null) return;
        sfxSource.pitch = Random.Range(0.95f, 1.05f);
        sfxSource.PlayOneShot(textScrollSFX, textScrollVolume);
    }

    public void PlayAttackEnemy()
    {
        if (attackEnemySFX == null || sfxSource == null) return;
        sfxSource.pitch = 1f;
        sfxSource.PlayOneShot(attackEnemySFX);
    }

    public void PlayHitByEnemy()
    {
        if (hitByEnemySFX == null || sfxSource == null) return;
        sfxSource.pitch = 1f;
        sfxSource.PlayOneShot(hitByEnemySFX);
    }

    public void PlayProjectileVolley()
    {
        if (projectileVolleySFX == null || sfxSource == null) return;
        sfxSource.pitch = Random.Range(0.95f, 1.05f);
        sfxSource.PlayOneShot(projectileVolleySFX, projectileVolleyVolume);
    }
}