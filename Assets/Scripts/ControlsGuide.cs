using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// A small "Controls" card on the right side of the screen.
// It shows by itself for a while at the start of Level 1, and H shows or hides it on any level.
// It puts itself into every scene that has a player, so nothing has to be added to the levels.
public class ControlsGuide : MonoBehaviour
{
    static ControlsGuide guideInstance;

    static readonly string[] controlLines =
    {
        "Move: A / D (Left Stick on Xbox gamepad)",
        "Jump: Space (A on Xbox gamepad)",
        "Kneel: hold S (Left Stick on Xbox gamepad)",
        "Staff: Left Click, V, (X on Xbox gamepad)",
        "Cast spell: Right Click, B, (RT on Xbox gamepad)",
        "Pick spell: 1-4, Scroll, (RB on Xbox gamepad)",
        "Quick cast: B  N  M  ,",
        "Shield: hold Shift (LB on Xbox gamepad)",
        "   (walk slowly while it is up)",
        "Light Orb: L (Y on Xbox gamepad)",
        "Unstuck: U      Menu: Esc (Start on Xbox gamepad)",
        "Hide or show this card: H"
    };

    const float StartShowSeconds = 14f;
    bool cardShown;
    float hideTime;
    float showStartTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void MakeGuide()
    {
        if (guideInstance != null)
        {
            return;
        }
        GameObject guideObject = new GameObject("Controls Guide");
        DontDestroyOnLoad(guideObject);
        guideInstance = guideObject.AddComponent<ControlsGuide>();
        guideInstance.WhenSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += WhenSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
    }

    void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        cardShown = false;
        if (loadedScene.name.StartsWith("Level1"))
        {
            ShowCard(StartShowSeconds);
        }
    }

    void ShowCard(float showSeconds)
    {
        cardShown = true;
        showStartTime = Time.unscaledTime;
        hideTime = Time.unscaledTime + showSeconds;
    }

    bool PlayerInScene()
    {
        foreach (Health oneHealth in Health.All)
        {
            if (oneHealth != null && oneHealth.team == Team.Player)
            {
                return true;
            }
        }
        return false;
    }

    void Update()
    {
        Keyboard keyboardInput = Keyboard.current;
        if (keyboardInput != null && keyboardInput.hKey.wasPressedThisFrame && PlayerInScene())
        {
            if (cardShown)
            {
                cardShown = false;
            }
            else
            {
                ShowCard(99999f);   // stays until H is pressed again
            }
        }
        if (cardShown && Time.unscaledTime >= hideTime)
        {
            cardShown = false;
        }
    }

    void OnGUI()
    {
        if (!cardShown || Time.timeScale == 0f || !PlayerInScene())
        {
            return;
        }
        // fades in, and fades out over the last second
        float cardAlpha = Mathf.Min(Mathf.Clamp01((Time.unscaledTime - showStartTime) / 0.4f), Mathf.Clamp01(hideTime - Time.unscaledTime));

        int lineSize = ScreenText.SizeFor(0.019f);   // slightly smaller so long lines fit cleanly
        float lineHeight = lineSize * 1.45f;
        float padding = Screen.width * 0.012f;

        // Measure the widest line so the box always fits the text without clipping
        GUIStyle measureStyle = new GUIStyle(GUI.skin.label);
        measureStyle.fontSize = lineSize;
        float maxLineWidth = Screen.width * 0.28f;
        for (int i = 0; i < controlLines.Length; i++)
        {
            float lineWidth = measureStyle.CalcSize(new GUIContent(controlLines[i])).x;
            if (lineWidth > maxLineWidth)
            {
                maxLineWidth = lineWidth;
            }
        }

        float cardWidth = maxLineWidth + padding * 2.5f;
        float cardHeight = lineHeight * (controlLines.Length + 1.5f) + padding * 2f;
        float cardLeft = Screen.width - cardWidth - Screen.width * PlayerHud.SafeEdge;   // inside the safe area
        float cardTop = (Screen.height - cardHeight) * 0.5f;

        Color oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f * cardAlpha);
        GUI.DrawTexture(new Rect(cardLeft, cardTop, cardWidth, cardHeight), Texture2D.whiteTexture);
        GUI.color = oldColor;

        Rect titleArea = new Rect(cardLeft + padding, cardTop + padding, cardWidth - padding * 2f, lineHeight * 1.2f);
        ScreenText.Draw(titleArea, "Controls", Mathf.RoundToInt(lineSize * 1.2f), TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f, cardAlpha), false);
        for (int lineIndex = 0; lineIndex < controlLines.Length; lineIndex++)
        {
            Rect lineArea = new Rect(cardLeft + padding, cardTop + padding + lineHeight * (lineIndex + 1.4f), cardWidth - padding * 2f, lineHeight);
            ScreenText.Draw(lineArea, controlLines[lineIndex], lineSize, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, cardAlpha), false);
        }
    }
}
