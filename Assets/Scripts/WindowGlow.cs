using System.Collections.Generic;
using UnityEngine;

// Put on a stained glass window: it flashes orange when the dragon's fire passes outside.
public class WindowGlow : MonoBehaviour
{
    public Color fireColor = new Color(1f, 0.55f, 0.2f, 1f);
    public Color restColor = new Color(0.55f, 0.55f, 0.7f, 1f);
    public float flashSeconds = 1.4f;

    static readonly List<WindowGlow> allWindows = new List<WindowGlow>();

    SpriteRenderer windowRenderer;
    float flashUntil;
    float flashDelay;

    void OnEnable()
    {
        allWindows.Add(this);
    }

    void OnDisable()
    {
        allWindows.Remove(this);
    }

    void Start()
    {
        windowRenderer = GetComponent<SpriteRenderer>();
    }

    public static void FlashAll()
    {
        foreach (WindowGlow oneWindow in allWindows)
        {
            oneWindow.flashDelay = Random.Range(0f, 0.6f);
            oneWindow.flashUntil = Time.time + oneWindow.flashDelay + oneWindow.flashSeconds;
        }
    }

    void Update()
    {
        if (windowRenderer == null)
        {
            return;
        }
        Color restShown = CastleLight.LightsBright ? Color.white : restColor;
        float flashLeft = flashUntil - Time.time;
        if (flashLeft > 0f && flashLeft < flashSeconds)
        {
            float flashShare = Mathf.Sin(flashLeft / flashSeconds * Mathf.PI);
            windowRenderer.color = Color.Lerp(restShown, fireColor, flashShare);
        }
        else
        {
            windowRenderer.color = restShown;
        }
    }
}
