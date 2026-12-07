using UnityEngine;

// A dark, cold haze over the whole screen while the dragon lives. Put it on the Main Camera.
// When CastleLight.BrightenAll() is called (the dragon is beaten) the haze fades away.
public class CastleGloom : MonoBehaviour
{
    public Color gloomColor = new Color(0.05f, 0.03f, 0.12f, 0.38f);
    public float fadeSeconds = 3f;

    SpriteRenderer gloomRenderer;
    float gloomAmount = 1f;

    void Start()
    {
        GameObject gloomObject = new GameObject("Gloom");
        gloomObject.transform.SetParent(transform, false);
        gloomObject.transform.localPosition = new Vector3(0f, 0f, 1f);
        gloomRenderer = gloomObject.AddComponent<SpriteRenderer>();
        Texture2D plainTexture = Texture2D.whiteTexture;
        gloomRenderer.sprite = Sprite.Create(plainTexture, new Rect(0, 0, plainTexture.width, plainTexture.height), new Vector2(0.5f, 0.5f), plainTexture.width);
        gloomRenderer.sortingLayerName = "ForegroundLayer";
        gloomRenderer.sortingOrder = 50;
        gloomObject.transform.localScale = new Vector3(60f, 40f, 1f);
    }

    void Update()
    {
        if (CastleLight.LightsBright)
        {
            gloomAmount = Mathf.MoveTowards(gloomAmount, 0f, Time.deltaTime / Mathf.Max(0.01f, fadeSeconds));
        }
        Color shownColor = gloomColor;
        shownColor.a *= gloomAmount;
        gloomRenderer.color = shownColor;
    }
}
