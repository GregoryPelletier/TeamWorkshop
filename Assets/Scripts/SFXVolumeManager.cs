using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SFXVolumeManager : MonoBehaviour
{
    const string PrefKey = "SFXVolume";
    const float DefaultVolume = 1f;

    [Tooltip("Optional: drag your title screen SFX Slider here, or leave empty to auto-find it on this object.")]
    [SerializeField] private Slider sfxSlider;

    static readonly Dictionary<AudioSource, float> BaseVolumes = new Dictionary<AudioSource, float>();

    public static float CurrentVolume => PlayerPrefs.GetFloat(PrefKey, DefaultVolume);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnAnySceneLoaded;
        SceneManager.sceneLoaded += OnAnySceneLoaded;
    }

    static void OnAnySceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyVolumeToSceneSFX();
    }

    void OnEnable()
    {
        ApplyVolumeToSceneSFX();
        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(CurrentVolume);
        }
    }

    void Start()
    {
        ApplyVolumeToSceneSFX();

        if (sfxSlider == null)
        {
            sfxSlider = GetComponent<Slider>();
        }

        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
            sfxSlider.SetValueWithoutNotify(CurrentVolume);
            sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        }
    }

    // You can also select this in the Slider's On Value Changed (Single) list if wiring manually
    public void SetSFXVolume(float value)
    {
        PlayerPrefs.SetFloat(PrefKey, Mathf.Clamp01(value));
        PlayerPrefs.Save();
        ApplyVolumeToSceneSFX();
    }

    public static void ApplyVolumeToSceneSFX()
    {
        float masterSfx = CurrentVolume;
        AudioSource[] allSources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include);

        foreach (AudioSource source in allSources)
        {
            if (source == null || source.gameObject.name == "LevelMusic")
            {
                continue;
            }

            // Cache each AudioSource's original Inspector volume so relative mix ratios stay intact
            if (!BaseVolumes.TryGetValue(source, out float baseVol))
            {
                baseVol = source.volume;
                BaseVolumes[source] = baseVol;
            }

            source.volume = baseVol * masterSfx;
        }
    }
}