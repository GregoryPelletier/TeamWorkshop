using UnityEngine;

// A crate, barrel or pot that breaks when the player hits it (staff or any spell).
// It bursts into pieces and drops a mana crystal, and sometimes a heart too.
// Needs a SpriteRenderer and a Health (team Neutral, Max Health 1 or 2) on the same object.
public class BreakableProp : MonoBehaviour
{
    [Tooltip("Share of the time it also drops a heart (0.4 = 40%).")]
    public float heartChance = 0.4f;
    public int pieceCount = 6;

    Health propHealth;
    SpriteRenderer propPicture;

    void Start()
    {
        propHealth = GetComponent<Health>();
        propPicture = GetComponent<SpriteRenderer>();
        if (propHealth != null)
        {
            propHealth.WasDefeated += Break;
        }
    }

    void OnDestroy()
    {
        if (propHealth != null)
        {
            propHealth.WasDefeated -= Break;
        }
    }

    void Break()
    {
        Vector3 propMiddle = propPicture != null ? propPicture.bounds.center : transform.position;
        PowerPickup.Drop(PowerPickup.PickupKind.Mana, propMiddle);
        if (Random.value < heartChance)
        {
            PowerPickup.Drop(PowerPickup.PickupKind.Health, propMiddle);
        }
        if (propPicture != null)
        {
            for (int pieceNumber = 0; pieceNumber < pieceCount; pieceNumber++)
            {
                MakePiece(propMiddle);
            }
        }
        PlayerMana.PlaySound("CrateBreak", 0.8f);
        Destroy(gameObject);
    }

    // A small chip of the prop's picture that flies out, spins and fades.
    void MakePiece(Vector3 propMiddle)
    {
        GameObject pieceObject = new GameObject("Prop Piece");
        pieceObject.transform.position = propMiddle + (Vector3)(Random.insideUnitCircle * 0.2f);
        pieceObject.transform.localScale = transform.lossyScale * Random.Range(0.25f, 0.4f);
        SpriteRenderer pieceRenderer = pieceObject.AddComponent<SpriteRenderer>();
        pieceRenderer.sprite = propPicture.sprite;
        pieceRenderer.sortingLayerID = propPicture.sortingLayerID;
        pieceRenderer.sortingOrder = propPicture.sortingOrder + 1;
        FlyingPiece flyingPiece = pieceObject.AddComponent<FlyingPiece>();
        flyingPiece.pieceColor = propPicture.color;   // the same level colour as the prop
        flyingPiece.flyVelocity = new Vector3(Random.Range(-3f, 3f), Random.Range(2.5f, 5.5f), 0f);
        flyingPiece.spinSpeed = Random.Range(-540f, 540f);
    }
}

// One piece of a broken prop: flies, falls, spins and fades out.
public class FlyingPiece : MonoBehaviour
{
    public Vector3 flyVelocity;
    public float spinSpeed;
    public Color pieceColor = Color.white;
    float bornTime;
    SpriteRenderer pieceRenderer;

    void Start()
    {
        bornTime = Time.time;
        pieceRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        flyVelocity.y -= 14f * Time.deltaTime;
        transform.position += flyVelocity * Time.deltaTime;
        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
        float pieceAge = Time.time - bornTime;
        Color fadeColor = pieceColor;
        fadeColor.a = Mathf.Clamp01(1f - (pieceAge - 0.4f) / 0.5f);
        pieceRenderer.color = fadeColor;
        if (pieceAge > 0.9f)
        {
            Destroy(gameObject);
        }
    }
}
