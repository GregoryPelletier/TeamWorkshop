using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonHoverPulse : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float pulseScale = 1.08f;
    public float speed = 4f;

    Vector3 originalScale;
    bool isHovering = false;

    void Start()
    {
        originalScale = transform.localScale;
    }

    void Update()
    {
        if (isHovering)
        {
            float scale = 1f + Mathf.Sin(Time.time * speed) * (pulseScale - 1f);
            transform.localScale = originalScale * scale;
        }
        else
        {
            transform.localScale = Vector3.Lerp(transform.localScale, originalScale, Time.deltaTime * speed);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
    }
}