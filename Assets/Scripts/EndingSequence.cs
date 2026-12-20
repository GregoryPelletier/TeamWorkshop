using UnityEngine;
using UnityEngine.InputSystem;

// The ending of Dragon's Toll (its own scene, Ending, loaded after the dragon is beaten).
// The castle stands under the night sky with the beaten dragon lying in front of it. Line by line the story
// is told under the mage's picture while the night turns to day and the dragon fades away. Then "The End",
// the team's credits scroll, and "Thank you for playing". Any key (or a controller button) shows the next
// line sooner; at the very end it goes back to the title screen.
public class EndingSequence : MonoBehaviour
{
    [Header("Pictures")]
    public Sprite nightPicture;
    public Sprite dayPicture;
    public Sprite[] dragonFallFrames = new Sprite[0];
    public Sprite magePortrait;
    public Sprite creditsScroll;

    [Header("Music")]
    public AudioClip endingMusic;
    [Range(0f, 1f)]
    public float musicVolume = 0.6f;

    [Header("Timing")]
    [Tooltip("Seconds each line of the story stays on the screen.")]
    public float secondsPerLine = 5f;
    public string titleSceneName = "TitleScreen";

    [TextArea(2, 4)]
    public string[] storyLines =
    {
        "The dragon falls, and its fire goes out at last.",
        "For years its fire kept the land in fear, and every village paid the dragon's toll.",
        "One young mage stood up to it, armed only with a wand and a will to learn.",
        "By beating the Skeleton, Fire Imp and Stone Golem bosses, the mage learned the spells of fire, storm and ice.",
        "Through the haunted halls of the castle, past knights, wraiths and furniture come alive, the mage pressed on.",
        "Now the night is over. Light returns to the castle, and the forests wake again.",
        "The dragon's toll is paid in full. The land is free."
    };

    enum EndingStep { Story, TheEnd, Credits }

    EndingStep endingStep = EndingStep.Story;
    int lineIndex;
    float stepStart;
    float sceneStart;
    SpriteRenderer nightRenderer;
    SpriteRenderer dayRenderer;
    SpriteRenderer dragonRenderer;
    float dragonFrameTimer;
    int dragonFrame;
    Camera mainCamera;
    string creditsText;
    string creditsShadow;
    int creditsSize;

    void Start()
    {
        mainCamera = Camera.main;
        nightRenderer = MakePicture("Night Castle", nightPicture, 0);
        dayRenderer = MakePicture("Day Castle", dayPicture, 1);
        dayRenderer.color = new Color(1f, 1f, 1f, 0f);
        FitToScreen(nightRenderer.transform, nightPicture);
        FitToScreen(dayRenderer.transform, dayPicture);
        if (dragonFallFrames.Length > 0)
        {
            dragonRenderer = MakePicture("Beaten Dragon", dragonFallFrames[0], 5);
            PlaceDragon();
        }
        if (endingMusic != null)
        {
            AudioSource musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.clip = endingMusic;
            musicSource.loop = true;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }
        sceneStart = Time.time;
        stepStart = Time.time;
    }

    SpriteRenderer MakePicture(string pictureName, Sprite pictureSprite, int drawOrder)
    {
        GameObject pictureObject = new GameObject(pictureName);
        pictureObject.transform.SetParent(transform, false);
        SpriteRenderer pictureRenderer = pictureObject.AddComponent<SpriteRenderer>();
        pictureRenderer.sprite = pictureSprite;
        pictureRenderer.sortingOrder = drawOrder;
        return pictureRenderer;
    }

    // stretches the castle picture so it fills the whole screen
    void FitToScreen(Transform pictureTransform, Sprite pictureSprite)
    {
        if (pictureSprite == null || mainCamera == null)
        {
            return;
        }
        float screenHeight = mainCamera.orthographicSize * 2f;
        float screenWidth = screenHeight * mainCamera.aspect;
        Vector2 pictureSize = pictureSprite.bounds.size;
        float fillScale = Mathf.Max(screenWidth / pictureSize.x, screenHeight / pictureSize.y);
        pictureTransform.localScale = new Vector3(fillScale, fillScale, 1f);
        pictureTransform.position = new Vector3(mainCamera.transform.position.x, mainCamera.transform.position.y, 0f);
    }

    // the dragon lies on the grass in front of the castle, to the right of the gate
    void PlaceDragon()
    {
        if (dragonRenderer == null || mainCamera == null || nightRenderer == null)
        {
            return;
        }
        Bounds castleBox = nightRenderer.bounds;
        float grassHeight = castleBox.min.y + castleBox.size.y * 0.05f;
        float dragonScale = castleBox.size.y * 0.75f / dragonRenderer.sprite.bounds.size.y;
        dragonRenderer.transform.localScale = new Vector3(-dragonScale, dragonScale, 1f);
        Bounds dragonBox = dragonRenderer.bounds;
        float footGap = dragonRenderer.transform.position.y - dragonBox.min.y;
        dragonRenderer.transform.position = new Vector3(castleBox.center.x + castleBox.size.x * 0.3f, grassHeight + footGap, 0f);
    }

    void Update()
    {
        float stepTime = Time.time - stepStart;
        float sceneTime = Time.time - sceneStart;

        // night slowly turns into day over the story
        float storyLength = storyLines.Length * secondsPerLine;
        float dayShare = Mathf.Clamp01((sceneTime - secondsPerLine * 4f) / (secondsPerLine * 2.5f));
        if (endingStep != EndingStep.Story)
        {
            dayShare = Mathf.Max(dayShare, 1f);
        }
        dayRenderer.color = new Color(1f, 1f, 1f, dayShare);

        UpdateDragon(sceneTime, storyLength);

        bool skipPressed = AnyButtonPressed();
        if (endingStep == EndingStep.Story)
        {
            if (stepTime >= secondsPerLine || (skipPressed && stepTime > 0.4f))
            {
                lineIndex++;
                stepStart = Time.time;
                if (lineIndex >= storyLines.Length)
                {
                    endingStep = EndingStep.TheEnd;
                }
            }
        }
        else if (endingStep == EndingStep.TheEnd)
        {
            if (stepTime >= 4f || (skipPressed && stepTime > 0.6f))
            {
                endingStep = EndingStep.Credits;
                stepStart = Time.time;
            }
        }
        else if (endingStep == EndingStep.Credits)
        {
            if (skipPressed && stepTime > 2.5f)
            {
                ScreenFader.FadeAndLoad(titleSceneName, 1.2f);
            }
        }
    }

    // the dragon gives a last shudder, then slowly fades away as the day comes
    void UpdateDragon(float sceneTime, float storyLength)
    {
        if (dragonRenderer == null)
        {
            return;
        }
        dragonFrameTimer += Time.deltaTime;
        if (dragonFrame < dragonFallFrames.Length - 1 && dragonFrameTimer >= 0.25f)
        {
            dragonFrameTimer = 0f;
            dragonFrame++;
            dragonRenderer.sprite = dragonFallFrames[dragonFrame];
        }
        float fadeShare = Mathf.Clamp01((sceneTime - secondsPerLine * 5f) / (secondsPerLine * 1.5f));
        if (endingStep != EndingStep.Story)
        {
            fadeShare = 1f;
        }
        dragonRenderer.color = new Color(1f, 1f - fadeShare * 0.35f, 1f - fadeShare * 0.35f, 1f - fadeShare);
    }

    bool AnyButtonPressed()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
        {
            return true;
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            return true;
        }
        if (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame))
        {
            return true;
        }
        return false;
    }

    void OnGUI()
    {
        float stepTime = Time.time - stepStart;
        if (endingStep == EndingStep.Story && lineIndex < storyLines.Length)
        {
            float fadeIn = Mathf.Clamp01(stepTime / 0.8f);
            float fadeOut = Mathf.Clamp01((secondsPerLine - stepTime) / 0.6f);
            DrawStoryLine(storyLines[lineIndex], Mathf.Min(fadeIn, fadeOut));
        }
        else if (endingStep == EndingStep.TheEnd)
        {
            float fadeIn = Mathf.Clamp01(stepTime / 1.2f);
            int endSize = ScreenText.SizeFor(0.12f);
            ScreenText.Draw(new Rect(0f, Screen.height * 0.3f, Screen.width, endSize * 1.6f), "The End", endSize, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.35f, fadeIn), false);
        }
        else if (endingStep == EndingStep.Credits)
        {
            DrawCredits(stepTime);
        }
    }

    // one line of the story in a dark band across the sky, with the mage's picture beside it
    void DrawStoryLine(string storyLine, float lineAlpha)
    {
        float bandHeight = Screen.height * 0.17f;
        Rect bandRect = new Rect(0f, Screen.height * PlayerHud.SafeEdge, Screen.width, bandHeight);   // across the sky, so the dragon on the grass stays in view
        Color oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f * lineAlpha);
        GUI.DrawTexture(bandRect, Texture2D.whiteTexture);
        float portraitSize = bandHeight * 0.85f;
        Rect portraitRect = new Rect(Screen.width * PlayerHud.SafeEdge, bandRect.y + (bandHeight - portraitSize) * 0.5f, portraitSize, portraitSize);
        if (magePortrait != null)
        {
            GUI.color = new Color(1f, 1f, 1f, lineAlpha);
            GUI.DrawTexture(portraitRect, magePortrait.texture, ScaleMode.ScaleToFit);
        }
        GUI.color = oldColor;
        float textLeft = portraitRect.xMax + Screen.width * 0.03f;
        Rect textRect = new Rect(textLeft, bandRect.y, Screen.width - textLeft - Screen.width * PlayerHud.SafeEdge, bandHeight);
        GUIStyle lineStyle = new GUIStyle(GUI.skin.label);
        lineStyle.fontSize = ScreenText.SizeFor(0.04f);
        lineStyle.fontStyle = FontStyle.Normal;   // plain letters with a thin dark edge are the easiest to read
        lineStyle.wordWrap = true;
        lineStyle.alignment = TextAnchor.MiddleLeft;
        lineStyle.normal.textColor = new Color(0f, 0f, 0f, lineAlpha);
        float outlineWidth = 1f;
        for (int stepX = -1; stepX <= 1; stepX++)
        {
            for (int stepY = -1; stepY <= 1; stepY++)
            {
                if (stepX == 0 && stepY == 0)
                {
                    continue;
                }
                GUI.Label(new Rect(textRect.x + stepX * outlineWidth, textRect.y + stepY * outlineWidth, textRect.width, textRect.height), storyLine, lineStyle);
            }
        }
        lineStyle.normal.textColor = new Color(1f, 0.93f, 0.75f, lineAlpha);
        GUI.Label(textRect, storyLine, lineStyle);
    }

    // everyone's credit files scrolling up on the scroll under the team's names, just like on the title screen
    void DrawCreditFiles(Rect scrollRect, float stepTime, float creditsAlpha)
    {
        // the same part of the scroll the title screen uses (0 to 1 across, and up from the bottom)
        Vector2 areaBottomLeft = new Vector2(0.2f, 0.19f);
        Vector2 areaTopRight = new Vector2(0.8f, 0.8f);
        Rect areaRect = new Rect(scrollRect.x + scrollRect.width * areaBottomLeft.x, scrollRect.y + scrollRect.height * (1f - areaTopRight.y), scrollRect.width * (areaTopRight.x - areaBottomLeft.x), scrollRect.height * (areaTopRight.y - areaBottomLeft.y));
        float pictureScale = scrollRect.height / 1248f;   // the title screen's scroll is 1248 units tall
        int textSize = Mathf.Max(10, Mathf.RoundToInt(26f * pictureScale));
        int nameSize = Mathf.RoundToInt(textSize * 1.5f);
        int biggerSize = Mathf.RoundToInt(textSize * 1.15f);
        int biggerNameSize = Mathf.RoundToInt(nameSize * 1.15f);
        if (creditsText == null || creditsSize != textSize)
        {
            creditsText = CreditsCrawl.CreditsAsText(new Color(1f, 0.72f, 0.25f), nameSize.ToString(), biggerSize.ToString(), biggerNameSize.ToString());
            creditsShadow = CreditsCrawl.CreditsAsText(new Color(0.12f, 0.06f, 0.02f), nameSize.ToString(), biggerSize.ToString(), biggerNameSize.ToString());
            creditsSize = textSize;
        }

        GUIStyle creditsStyle = new GUIStyle(GUI.skin.label);
        creditsStyle.fontSize = textSize;
        creditsStyle.richText = true;
        creditsStyle.wordWrap = true;
        creditsStyle.alignment = TextAnchor.UpperCenter;
        float textHeight = creditsStyle.CalcHeight(new GUIContent(creditsText), areaRect.width);

        // after a short wait the text rises from below the area and starts over once it has all gone by
        float movedDistance = Mathf.Max(0f, stepTime - 1f) * 35f * pictureScale;
        float loopLength = textHeight + areaRect.height;
        float textTop = areaRect.height - (movedDistance % loopLength);

        Color oldColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, creditsAlpha);
        GUI.BeginGroup(areaRect);   // only the part inside the area shows
        creditsStyle.normal.textColor = new Color(0.12f, 0.06f, 0.02f);
        for (int stepX = -1; stepX <= 1; stepX++)
        {
            for (int stepY = -1; stepY <= 1; stepY++)
            {
                if (stepX == 0 && stepY == 0)
                {
                    continue;
                }
                GUI.Label(new Rect(stepX, textTop + stepY, areaRect.width, textHeight), creditsShadow, creditsStyle);
            }
        }
        creditsStyle.normal.textColor = new Color(1f, 0.88f, 0.6f);
        GUI.Label(new Rect(0f, textTop, areaRect.width, textHeight), creditsText, creditsStyle);
        GUI.EndGroup();
        GUI.color = oldColor;
    }

    // the team's credits scroll in the middle, with thanks above and how to go on below
    void DrawCredits(float stepTime)
    {
        float creditsAlpha = Mathf.Clamp01(stepTime / 1.2f);
        int thanksSize = ScreenText.SizeFor(0.055f);
        ScreenText.Draw(new Rect(0f, Screen.height * PlayerHud.SafeEdge, Screen.width, thanksSize * 1.6f), "Thank you for playing Dragon's Toll!", thanksSize, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.35f, creditsAlpha), false);
        if (creditsScroll != null)
        {
            float scrollHeight = Screen.height * 0.7f;
            float scrollWidth = scrollHeight * creditsScroll.rect.width / creditsScroll.rect.height;
            Rect scrollRect = new Rect((Screen.width - scrollWidth) * 0.5f, Screen.height * 0.14f, scrollWidth, scrollHeight);
            Color oldColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, creditsAlpha);
            Rect spriteArea = creditsScroll.textureRect;
            Texture scrollTexture = creditsScroll.texture;
            Rect textureCoords = new Rect(spriteArea.x / scrollTexture.width, spriteArea.y / scrollTexture.height, spriteArea.width / scrollTexture.width, spriteArea.height / scrollTexture.height);
            GUI.DrawTextureWithTexCoords(scrollRect, scrollTexture, textureCoords);
            GUI.color = oldColor;
            DrawCreditFiles(scrollRect, stepTime, creditsAlpha);
        }
        if (stepTime > 2.5f)
        {
            float promptPulse = 0.8f + 0.2f * Mathf.Sin((stepTime - 2.5f) * 3f);
            int promptSize = ScreenText.SizeFor(0.035f);
            ScreenText.Draw(new Rect(0f, Screen.height * 0.88f, Screen.width, promptSize * 1.6f), "Press any key to return to the title screen", promptSize, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, promptPulse), true);
        }
    }
}
