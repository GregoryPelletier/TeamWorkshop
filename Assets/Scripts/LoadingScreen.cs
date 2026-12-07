using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadingScreen : MonoBehaviour
{
    public static LoadingScreen Instance { get; private set; }

    [Header("Settings")]
    [Tooltip("Minimum seconds the loading screen stays visible so it doesn't abruptly flash.")]
    public float minDisplayTime = 0.75f;
    public Color backgroundColor = new Color(0.08f, 0.08f, 0.11f, 1f);
    public Color barFillColor = new Color(0.85f, 0.65f, 0.2f, 1f);

    CanvasGroup canvasGroup;
    Slider progressBar;
    Text statusText;
    bool isLoading;

    // Automatically creates the LoadingScreen before the first scene loads
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        if (Instance != null) return;
        GameObject obj = new GameObject("Loading Screen");
        DontDestroyOnLoad(obj);
        Instance = obj.AddComponent<LoadingScreen>();
        Instance.BuildUI();
    }

    // Call this from anywhere in your game instead of SceneManager.LoadScene("SceneName")
    public static void LoadScene(string sceneName)
    {
        if (Instance == null) Init();
        if (!Instance.isLoading)
        {
            Instance.StartCoroutine(Instance.LoadRoutine(sceneName));
        }
    }

    IEnumerator LoadRoutine(string sceneName)
    {
        isLoading = true;
        Time.timeScale = 1f; // Ensure game isn't frozen if loaded from PauseMenu

        // Fade in
        canvasGroup.blocksRaycasts = true;
        while (canvasGroup.alpha < 1f)
        {
            canvasGroup.alpha += Time.unscaledDeltaTime * 5f;
            yield return null;
        }

        // Start loading the target scene in the background
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        operation.allowSceneActivation = false;

        float timer = 0f;
        while (!operation.isDone)
        {
            timer += Time.unscaledDeltaTime;

            // Unity caps async progress at 0.9 until allowSceneActivation is true
            float rawProgress = Mathf.Clamp01(operation.progress / 0.9f);
            float timedProgress = Mathf.Clamp01(timer / minDisplayTime);
            float displayProgress = Mathf.Min(rawProgress, timedProgress);

            progressBar.value = displayProgress;
            statusText.text = $"Loading... {Mathf.RoundToInt(displayProgress * 100f)}%";

            if (rawProgress >= 1f && timer >= minDisplayTime)
            {
                operation.allowSceneActivation = true;
            }

            yield return null;
        }

        // Fade out once the new scene is ready
        while (canvasGroup.alpha > 0f)
        {
            canvasGroup.alpha -= Time.unscaledDeltaTime * 5f;
            yield return null;
        }
        canvasGroup.blocksRaycasts = false;
        isLoading = false;
    }

    void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999; // Always renders on top of gameplay and HUD

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        gameObject.AddComponent<GraphicRaycaster>();

        canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;

        // Fullscreen dark background
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = backgroundColor;
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        // Status text
        GameObject textObj = new GameObject("StatusText");
        textObj.transform.SetParent(bgObj.transform, false);
        statusText = textObj.AddComponent<Text>();
        statusText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        statusText.fontSize = 42;
        statusText.alignment = TextAnchor.MiddleCenter;
        statusText.color = Color.white;
        statusText.text = "Loading... 0%";
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchoredPosition = new Vector2(0f, 45f);
        textRect.sizeDelta = new Vector2(600f, 80f);

        // Progress bar container
        GameObject sliderObj = new GameObject("ProgressBar");
        sliderObj.transform.SetParent(bgObj.transform, false);
        progressBar = sliderObj.AddComponent<Slider>();
        progressBar.interactable = false;
        RectTransform sliderRect = sliderObj.GetComponent<RectTransform>();
        sliderRect.anchoredPosition = new Vector2(0f, -20f);
        sliderRect.sizeDelta = new Vector2(600f, 30f);

        // Bar background
        GameObject barBgObj = new GameObject("BarBackground");
        barBgObj.transform.SetParent(sliderObj.transform, false);
        Image barBgImage = barBgObj.AddComponent<Image>();
        barBgImage.color = new Color(0.2f, 0.2f, 0.25f, 1f);
        RectTransform barBgRect = barBgObj.GetComponent<RectTransform>();
        barBgRect.anchorMin = Vector2.zero;
        barBgRect.anchorMax = Vector2.one;
        barBgRect.sizeDelta = Vector2.zero;

        // Bar fill area
        GameObject fillAreaObj = new GameObject("FillArea", typeof(RectTransform));
        fillAreaObj.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRect = fillAreaObj.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.sizeDelta = Vector2.zero;

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(fillAreaObj.transform, false);
        Image fillImage = fillObj.AddComponent<Image>();
        fillImage.color = barFillColor;
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.sizeDelta = Vector2.zero;

        progressBar.fillRect = fillRect;
    }
}