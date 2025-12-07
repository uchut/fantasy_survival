using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour {
    public static AudioManager Instance { get; private set; }

    [Header("BGM 설정")]
    [HideInInspector] private AudioSource bgmAudioSource;

    [Header("SFX 설정")]
    [SerializeField] private AudioClip footstepSound;
    [SerializeField] private AudioClip monsterHitSound;
    [HideInInspector] private AudioSource sfxAudioSource;
    

    void Awake() {
        if (Instance == null) {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (bgmAudioSource == null) {
                var sources = GetComponents<AudioSource>();
                bgmAudioSource = sources[0];
                if (sfxAudioSource == null && sources.Length > 1) {
                    sfxAudioSource = sources[1];
                }
            }
        } else {
            Destroy(gameObject);
        }
    }

    void Start() {
        float savedMusicVolume = PlayerPrefs.GetFloat(PrefKeys.MusicVolume, 1f);
        SetMusicVolume(savedMusicVolume);

        float savedSfxVolume = PlayerPrefs.GetFloat(PrefKeys.SoundFxVolume, 1f);
        SetSfxVolume(savedSfxVolume);
    }

    public void SetMusicVolume(float volume) {
        float normalizedVolume = volume / 10f;
        normalizedVolume = Mathf.Clamp01(normalizedVolume);

        if (bgmAudioSource != null) {
            bgmAudioSource.volume = normalizedVolume;
        }
    }

    public void SetSfxVolume(float volume) {
        float normalizedVolume = volume / 10f;
        normalizedVolume = Mathf.Clamp01(normalizedVolume);

        if (sfxAudioSource != null) {
            sfxAudioSource.volume = normalizedVolume;
        }
    }

    public void PlayFootstepSound() {
        if (sfxAudioSource != null && footstepSound != null) {
            sfxAudioSource.PlayOneShot(footstepSound);
        }
    }
    public void PlayMonsterHitSound() {
        if (sfxAudioSource != null && monsterHitSound != null) {
            // PlayOneShot은 현재 재생 중인 소리를 멈추지 않고 겹쳐서 재생
            sfxAudioSource.PlayOneShot(monsterHitSound);
        }
    }

}