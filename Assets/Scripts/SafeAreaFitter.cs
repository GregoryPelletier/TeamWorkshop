using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Keeps every button on a menu screen inside the TV safe area (the inner 90% of the screen), whatever the
// monitor's shape (16:9, 16:10, 4:3, ultra wide...). A button that would sit closer than 5% to an edge is
// slid inward just enough. It checks again whenever the screen or window changes size.
// Added to every screen-space canvas by code when a scene loads, so nothing needs setting up.
public class SafeAreaFitter : MonoBehaviour
{
    readonly List<RectTransform> buttonBoxes = new List<RectTransform>();
    readonly List<Vector2> startSpots = new List<Vector2>();
    int fittedWidth;
    int fittedHeight;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Setup()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        SceneManager.sceneLoaded += WhenSceneLoaded;
        AddToCanvases();
    }

    static void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        AddToCanvases();
    }

    static void AddToCanvases()
    {
        foreach (Canvas oneCanvas in FindObjectsByType<Canvas>())
        {
            bool onScreen = oneCanvas.isRootCanvas && oneCanvas.renderMode != RenderMode.WorldSpace;
            if (onScreen && oneCanvas.GetComponent<SafeAreaFitter>() == null)
            {
                oneCanvas.gameObject.AddComponent<SafeAreaFitter>();
            }
        }
    }

    void Start()
    {
        FitMenuLayout();
        foreach (Selectable oneButton in GetComponentsInChildren<Selectable>(true))
        {
            RectTransform buttonBox = oneButton.GetComponent<RectTransform>();
            buttonBoxes.Add(buttonBox);
            startSpots.Add(buttonBox.anchoredPosition);
        }
    }

    // A menu with a full-screen background video (the title screen) keeps its 16:9 look on any screen:
    // the canvas grows to fit (Expand) instead of stretching, the video keeps its shape (black bars if needed),
    // and panels pinned to the bottom left corner are re-pinned to the middle so they stay centered.
    void FitMenuLayout()
    {
        CanvasScaler menuScaler = GetComponent<CanvasScaler>();
        Transform videoObject = FindChildNamed(transform, "VideoBackground");
        if (menuScaler == null || videoObject == null || menuScaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
        {
            return;
        }
        menuScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Camera menuCamera = Camera.main;
        if (menuCamera != null)
        {
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = Color.black;   // black bars around the video on screens that are not 16:9
        }
        Vector2 referenceSize = menuScaler.referenceResolution;
        if (videoObject.GetComponent<AspectRatioFitter>() == null)
        {
            AspectRatioFitter videoShape = videoObject.gameObject.AddComponent<AspectRatioFitter>();
            videoShape.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            videoShape.aspectRatio = referenceSize.x / referenceSize.y;
        }
        foreach (RectTransform childBox in GetComponentsInChildren<RectTransform>(true))
        {
            RectTransform parentBox = childBox.parent as RectTransform;
            if (childBox == transform || parentBox == null)
            {
                continue;
            }
            // only things laid out on the whole 1920 by 1080 screen: on the canvas itself, or on a panel stretched over all of it
            bool parentIsScreen = parentBox == transform || (parentBox.anchorMin == Vector2.zero && parentBox.anchorMax == Vector2.one && parentBox.sizeDelta == Vector2.zero && (parentBox.parent == transform));
            bool pinnedBottomLeft = childBox.anchorMin == Vector2.zero && childBox.anchorMax == Vector2.zero;
            if (parentIsScreen && pinnedBottomLeft)
            {
                childBox.anchorMin = new Vector2(0.5f, 0.5f);
                childBox.anchorMax = new Vector2(0.5f, 0.5f);
                childBox.anchoredPosition = childBox.anchoredPosition - referenceSize * 0.5f;
            }
        }
    }

    // Many button pictures have empty see-through space around the art. Shrink the corners to the part that
    // is really drawn (from the sprite's outline), so a button is only moved as far as its art needs.
    static void TrimToPicture(RectTransform buttonBox, Vector3[] boxCorners)
    {
        Image buttonImage = buttonBox.GetComponent<Image>();
        if (buttonImage == null || buttonImage.sprite == null || buttonImage.preserveAspect)
        {
            return;
        }
        Sprite buttonSprite = buttonImage.sprite;
        Bounds spriteBounds = buttonSprite.bounds;
        if (spriteBounds.size.x <= 0f || spriteBounds.size.y <= 0f)
        {
            return;
        }
        Vector2 lowest = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 highest = new Vector2(float.MinValue, float.MinValue);
        foreach (Vector2 outlinePoint in buttonSprite.vertices)
        {
            lowest = Vector2.Min(lowest, outlinePoint);
            highest = Vector2.Max(highest, outlinePoint);
        }
        float leftShare = (lowest.x - spriteBounds.min.x) / spriteBounds.size.x;
        float rightShare = (highest.x - spriteBounds.min.x) / spriteBounds.size.x;
        float bottomShare = (lowest.y - spriteBounds.min.y) / spriteBounds.size.y;
        float topShare = (highest.y - spriteBounds.min.y) / spriteBounds.size.y;
        Vector3 boxMin = boxCorners[0];
        Vector3 boxMax = boxCorners[2];
        boxCorners[0] = new Vector3(Mathf.Lerp(boxMin.x, boxMax.x, leftShare), Mathf.Lerp(boxMin.y, boxMax.y, bottomShare), boxMin.z);
        boxCorners[2] = new Vector3(Mathf.Lerp(boxMin.x, boxMax.x, rightShare), Mathf.Lerp(boxMin.y, boxMax.y, topShare), boxMax.z);
    }

    static Transform FindChildNamed(Transform parentObject, string childName)
    {
        foreach (Transform childObject in parentObject.GetComponentsInChildren<Transform>(true))
        {
            if (childObject.name == childName)
            {
                return childObject;
            }
        }
        return null;
    }

    void LateUpdate()
    {
        if (Screen.width == fittedWidth && Screen.height == fittedHeight)
        {
            return;
        }
        fittedWidth = Screen.width;
        fittedHeight = Screen.height;
        FitButtons();
    }

    void FitButtons()
    {
        for (int buttonIndex = 0; buttonIndex < buttonBoxes.Count; buttonIndex++)
        {
            if (buttonBoxes[buttonIndex] != null)
            {
                buttonBoxes[buttonIndex].anchoredPosition = startSpots[buttonIndex];
            }
        }
        Canvas.ForceUpdateCanvases();
        float safeLeft = Screen.width * PlayerHud.SafeEdge;
        float safeRight = Screen.width * (1f - PlayerHud.SafeEdge);
        float safeBottom = Screen.height * PlayerHud.SafeEdge;
        float safeTop = Screen.height * (1f - PlayerHud.SafeEdge);
        Vector3[] boxCorners = new Vector3[4];
        foreach (RectTransform buttonBox in buttonBoxes)
        {
            if (buttonBox == null)
            {
                continue;
            }
            buttonBox.GetWorldCorners(boxCorners);   // on a screen-space canvas these are screen pixels
            TrimToPicture(buttonBox, boxCorners);
            float moveX = 0f;
            float moveY = 0f;
            if (boxCorners[0].x < safeLeft)
            {
                moveX = safeLeft - boxCorners[0].x;
            }
            else if (boxCorners[2].x > safeRight)
            {
                moveX = safeRight - boxCorners[2].x;
            }
            if (boxCorners[0].y < safeBottom)
            {
                moveY = safeBottom - boxCorners[0].y;
            }
            else if (boxCorners[2].y > safeTop)
            {
                moveY = safeTop - boxCorners[2].y;
            }
            if (moveX != 0f || moveY != 0f)
            {
                buttonBox.position += new Vector3(moveX, moveY, 0f);
            }
        }
    }
}
