using System.Collections.Generic;
using UnityEngine;

// While the mage is safe after a hit (see Health.IsInvulnerable), his body flickers on and off quickly,
// so he looks see-through. When the safe time ends, every part he had showing is shown again.
// Health adds it to the player the first time he is hit, so nothing needs setting up.
public class HurtFlicker : MonoBehaviour
{
    const float flickerEvery = 0.06f;   // seconds between showing and hiding

    readonly List<Renderer> bodyParts = new List<Renderer>();
    float flickerUntil;
    float nextSwitch;
    bool partsHidden;

    // Flickers for this many seconds (a new hit starts it over).
    public void FlickerFor(float flickerSeconds)
    {
        if (bodyParts.Count == 0)
        {
            FindBodyParts();
        }
        flickerUntil = Time.time + flickerSeconds;
        nextSwitch = Time.time;
    }

    // the mage's model and pictures, but not the shield bubble or anything else he carries
    void FindBodyParts()
    {
        foreach (Renderer onePart in GetComponentsInChildren<Renderer>())
        {
            bool isBody = onePart is SkinnedMeshRenderer || onePart is MeshRenderer || onePart is SpriteRenderer;
            if (isBody && onePart.enabled && onePart.gameObject.name != "Shield Bubble")
            {
                bodyParts.Add(onePart);
            }
        }
    }

    void Update()
    {
        if (bodyParts.Count == 0)
        {
            return;
        }
        if (Time.time >= flickerUntil)
        {
            if (partsHidden)
            {
                ShowParts(true);
            }
            return;
        }
        if (Time.time >= nextSwitch)
        {
            nextSwitch = Time.time + flickerEvery;
            ShowParts(partsHidden);
        }
    }

    void ShowParts(bool showNow)
    {
        partsHidden = !showNow;
        foreach (Renderer onePart in bodyParts)
        {
            if (onePart != null)
            {
                onePart.enabled = showNow;
            }
        }
    }

    void OnDisable()
    {
        if (partsHidden)
        {
            ShowParts(true);
        }
    }
}
