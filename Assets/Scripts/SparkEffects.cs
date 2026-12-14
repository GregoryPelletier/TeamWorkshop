using UnityEngine;

// Little glowing sparks for spells, hits and defeats, drawn in code so no picture or particle file is needed.
//   SparkEffects.Burst(...)  throws a puff of sparks out from one spot (a spell cast, an impact, a defeat).
//   SparkTrail               put on a flying spell: it leaves a short trail of embers behind it.
public static class SparkEffects
{
    static Sprite dotSprite;

    // a soft round dot, made once
    public static Sprite DotSprite()
    {
        if (dotSprite != null)
        {
            return dotSprite;
        }
        int pictureSize = 32;
        Texture2D dotTexture = new Texture2D(pictureSize, pictureSize, TextureFormat.RGBA32, false);
        dotTexture.filterMode = FilterMode.Bilinear;
        float halfSize = pictureSize * 0.5f;
        for (int rowIndex = 0; rowIndex < pictureSize; rowIndex++)
        {
            for (int columnIndex = 0; columnIndex < pictureSize; columnIndex++)
            {
                float centerDistance = new Vector2(columnIndex + 0.5f - halfSize, rowIndex + 0.5f - halfSize).magnitude / halfSize;
                float dotAlpha = Mathf.Clamp01(1f - centerDistance);
                dotTexture.SetPixel(columnIndex, rowIndex, new Color(1f, 1f, 1f, dotAlpha * dotAlpha));
            }
        }
        dotTexture.Apply();
        dotSprite = Sprite.Create(dotTexture, new Rect(0, 0, pictureSize, pictureSize), new Vector2(0.5f, 0.5f), pictureSize * 8f);
        return dotSprite;
    }

    // A puff of sparks flying out from a spot. sizeScale 1 is a normal spark (about 0.12 units across).
    public static void Burst(Vector3 burstSpot, Color firstColor, Color secondColor, int sparkCount, float burstSpeed, float sizeScale, SpriteRenderer layerFrom)
    {
        for (int sparkIndex = 0; sparkIndex < sparkCount; sparkIndex++)
        {
            Vector2 flyDirection = Random.insideUnitCircle.normalized;
            Vector3 startVelocity = flyDirection * burstSpeed * Random.Range(0.4f, 1f);
            Color sparkColor = Color.Lerp(firstColor, secondColor, Random.value);
            MakeSpark(burstSpot, startVelocity, sparkColor, Random.Range(0.25f, 0.5f), sizeScale * Random.Range(0.6f, 1.2f), 2f, layerFrom);
        }
    }

    public static void MakeSpark(Vector3 sparkSpot, Vector3 startVelocity, Color sparkColor, float lifeSeconds, float sizeScale, float fallSpeed, SpriteRenderer layerFrom)
    {
        GameObject sparkObject = new GameObject("Spark");
        sparkObject.transform.position = new Vector3(sparkSpot.x, sparkSpot.y, 0f);
        sparkObject.transform.localScale = Vector3.one * sizeScale;
        SpriteRenderer sparkRenderer = sparkObject.AddComponent<SpriteRenderer>();
        sparkRenderer.sprite = DotSprite();
        sparkRenderer.color = sparkColor;
        if (layerFrom != null)
        {
            sparkRenderer.sharedMaterial = layerFrom.sharedMaterial;   // lit the same way as the thing it comes from
            sparkRenderer.sortingLayerID = layerFrom.sortingLayerID;
            sparkRenderer.sortingOrder = layerFrom.sortingOrder + 2;
        }
        else
        {
            EnemyProjectile.DrawInFront(sparkRenderer);
        }
        Spark oneSpark = sparkObject.AddComponent<Spark>();
        oneSpark.flyVelocity = startVelocity;
        oneSpark.lifeSeconds = lifeSeconds;
        oneSpark.fallSpeed = fallSpeed;
        oneSpark.sparkColor = sparkColor;
    }
}

// One spark: drifts, slows down, shrinks and fades away.
public class Spark : MonoBehaviour
{
    public Vector3 flyVelocity;
    public float lifeSeconds = 0.4f;
    public float fallSpeed = 2f;
    public Color sparkColor = Color.white;
    float bornTime;
    Vector3 startScale;
    SpriteRenderer sparkRenderer;

    void Start()
    {
        bornTime = Time.time;
        startScale = transform.localScale;
        sparkRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        float sparkAge = (Time.time - bornTime) / lifeSeconds;
        if (sparkAge >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        flyVelocity *= 1f - 3f * Time.deltaTime;
        flyVelocity.y -= fallSpeed * Time.deltaTime;
        transform.position += flyVelocity * Time.deltaTime;
        transform.localScale = startScale * (1f - sparkAge * 0.6f);
        Color fadeColor = sparkColor;
        fadeColor.a = sparkColor.a * (1f - sparkAge);
        sparkRenderer.color = fadeColor;
    }
}

// Put on a flying spell: leaves a trail of embers behind it while it moves.
public class SparkTrail : MonoBehaviour
{
    public Color firstColor = new Color(1f, 0.85f, 0.3f);
    public Color secondColor = new Color(1f, 0.35f, 0.05f);
    public float sparksPerSecond = 40f;
    public float sizeScale = 0.8f;
    public float riseSpeed = 0.6f;   // embers drift up a little (negative falls)
    float sparkTimer;
    SpriteRenderer myPicture;

    void Start()
    {
        myPicture = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        sparkTimer += Time.deltaTime * sparksPerSecond;
        while (sparkTimer >= 1f)
        {
            sparkTimer -= 1f;
            Vector3 sparkSpot = transform.position + (Vector3)(Random.insideUnitCircle * 0.06f);
            Vector3 driftVelocity = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0f, 0.4f), 0f);
            Color sparkColor = Color.Lerp(firstColor, secondColor, Random.value);
            SparkEffects.MakeSpark(sparkSpot, driftVelocity, sparkColor, Random.Range(0.2f, 0.4f), sizeScale * Random.Range(0.5f, 1f), -riseSpeed, myPicture);
        }
    }
}
