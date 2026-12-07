using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MusicVolumeManager : MonoBehaviour
{
    const string PrefKey = "MusicVolume";
    const float DefaultVolume = 0.75f; // 75% of the capped max volume
    public const float MaxMusicVolume = 0.4f; // 100% on any slider will never exceed 0.4 on the AudioSource

    [Tooltip("Optional: drag your title screen Slider here, or leave empty to auto-find it.")]
    [SerializeField] private Slider volumeSlider;

    public static float CurrentVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKey, DefaultVolume));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnAnySceneLoaded;
        SceneManager.sceneLoaded += OnAnySceneLoaded;
    }

    static void OnAnySceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyVolumeToSceneMusic();
    }

    void OnEnable()
    {
        ApplyVolumeToSceneMusic();
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(CurrentVolume);
        }
    }

    void Start()
    {
        ApplyVolumeToSceneMusic();

        if (volumeSlider == null)
        {
            volumeSlider = GetComponent<Slider>();
        }

        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.SetValueWithoutNotify(CurrentVolume);
            volumeSlider.onValueChanged.AddListener(SetMusicVolume);
        }
    }

    public void SetMusicVolume(float value)
    {
        PlayerPrefs.SetFloat(PrefKey, Mathf.Clamp01(value));
        PlayerPrefs.Save();
        ApplyVolumeToSceneMusic();
    }

    public static void ApplyVolumeToSceneMusic()
    {
        GameObject musicObj = GameObject.Find("LevelMusic");
        if (musicObj != null && musicObj.TryGetComponent<AudioSource>(out AudioSource musicSource))
        {
            musicSource.volume = CurrentVolume * MaxMusicVolume;
        }
    }
}