using UnityEngine;
using UnityEngine.EventSystems;

// The chosen menu button gently pulses. It follows the selected button (mouse, keyboard or controller),
// so only one button pulses at a time. MenuButtonFeel makes the mouse select the button it is over.
public class ButtonHoverPulse : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    public float pulseScale = 1.08f;
    public float speed = 4f;

    Vector3 originalScale;
    bool isChosen = false;
    bool scaleSaved = false;

    void Start()
    {
        SaveScale();
    }

    void SaveScale()
    {
        if (!scaleSaved)
        {
            originalScale = transform.localScale;
            scaleSaved = true;
        }
    }

    void Update()
    {
        if (isChosen)
        {
            float scale = 1f + Mathf.Sin(Time.unscaledTime * speed) * (pulseScale - 1f);
            transform.localScale = originalScale * scale;
        }
        else
        {
            transform.localScale = Vector3.Lerp(transform.localScale, originalScale, Time.unscaledDeltaTime * speed);
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        SaveScale();
        isChosen = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isChosen = false;
    }

    // a panel closing never leaves a button stuck big
    void OnDisable()
    {
        isChosen = false;
        if (scaleSaved)
        {
            transform.localScale = originalScale;
        }
    }
}
