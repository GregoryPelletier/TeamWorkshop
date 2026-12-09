using UnityEngine;

// A glowing mana crystal or heart lying in the level. Walk into it to get mana (or health) back,
// never more than the max. Enemies sometimes drop a crystal when beaten, and breakable crates and
// barrels (BreakableProp) drop them too. Made by code with PowerPickup.Drop, so it needs no prefab.
public class PowerPickup : MonoBehaviour
{
    public enum PickupKind { Mana, Health }

    public PickupKind pickupKind = PickupKind.Mana;
    [Tooltip("Mana (or health points) it gives.")]
    public float giveAmount = 10f;
    public float pickupDistance = 0.6f;
    [Tooltip("Seconds before it fades away (0 = it stays).")]
    public float lastsFor = 25f;

    // share of beaten enemies that drop a mana crystal (0.35 = about one in three)
    public static float enemyDropChance = 0.35f;

    SpriteRenderer pickupPicture;
    Transform playerTransform;
    Vector3 restSpot;
    Vector3 flyVelocity;
    bool landed;
    float bornTime;

    // Makes a pickup at this spot that pops up a little and falls to the ground.
    public static PowerPickup Drop(PickupKind wantedKind, Vector3 dropSpot)
    {
        GameObject pickupObject = new GameObject(wantedKind == PickupKind.Mana ? "Mana Crystal" : "Heart");
        pickupObject.transform.position = new Vector3(dropSpot.x, dropSpot.y, 0f);
        PowerPickup newPickup = pickupObject.AddComponent<PowerPickup>();
        newPickup.pickupKind = wantedKind;
        newPickup.giveAmount = wantedKind == PickupKind.Mana ? 10f : 2f;
        newPickup.flyVelocity = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(3.5f, 5f), 0f);
        return newPickup;
    }

    // Called by Health when an enemy is beaten: sometimes it drops a crystal.
    public static void MaybeDropFrom(Health beatenEnemy)
    {
        if (beatenEnemy.GetComponent<LivingDecoration>() != null)
        {
            return;   // living furniture goes back to sleep instead of being beaten
        }
        // big enemies (bosses) always drop one
        bool alwaysDrops = beatenEnemy.maxHealth >= 20;
        if (alwaysDrops || Random.value < enemyDropChance)
        {
            Drop(PickupKind.Mana, beatenEnemy.transform.position + Vector3.up * 0.6f);
        }
    }

    void Start()
    {
        bornTime = Time.time;
        pickupPicture = gameObject.AddComponent<SpriteRenderer>();
        pickupPicture.sprite = Resources.Load<Sprite>(pickupKind == PickupKind.Mana ? "HUD/HudMana" : "HUD/HudHeart");
        pickupPicture.sortingOrder = 20;
        transform.localScale = Vector3.one * 0.45f;
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            playerTransform = playerMovement.transform;
        }
        if (flyVelocity == Vector3.zero)
        {
            landed = true;
            restSpot = transform.position;
        }
    }

    void Update()
    {
        if (!landed)
        {
            FallToGround();
        }
        else
        {
            // float up and down and pulse so it is easy to spot
            float bobWave = Mathf.Sin((Time.time - bornTime) * 3f);
            transform.position = restSpot + new Vector3(0f, 0.25f + bobWave * 0.08f, 0f);
            transform.localScale = Vector3.one * (0.45f + bobWave * 0.03f);
        }
        float timeLeft = lastsFor - (Time.time - bornTime);
        if (lastsFor > 0f && timeLeft < 4f)
        {
            // blinks for its last few seconds, then is gone
            bool blinkOn = Mathf.FloorToInt(timeLeft * 6f) % 2 == 0;
            pickupPicture.enabled = blinkOn;
            if (timeLeft <= 0f)
            {
                Destroy(gameObject);
                return;
            }
        }
        TryPickUp();
    }

    void FallToGround()
    {
        flyVelocity.y -= 14f * Time.deltaTime;
        Vector3 nextSpot = transform.position + flyVelocity * Time.deltaTime;
        if (flyVelocity.y < 0f)
        {
            RaycastHit2D groundHit = Physics2D.Raycast(transform.position, Vector2.down, Mathf.Abs(flyVelocity.y * Time.deltaTime) + 0.05f, Physics2D.DefaultRaycastLayers);
            if (groundHit.collider != null && !groundHit.collider.isTrigger)
            {
                landed = true;
                restSpot = new Vector3(nextSpot.x, groundHit.point.y, 0f);
                return;
            }
        }
        transform.position = nextSpot;
        // fell out of the level: put it where it started falling
        if (Time.time - bornTime > 3f)
        {
            landed = true;
            restSpot = transform.position;
        }
    }

    void TryPickUp()
    {
        if (playerTransform == null || Time.time - bornTime < 0.4f)
        {
            return;
        }
        Vector2 playerMiddle = (Vector2)playerTransform.position + new Vector2(0f, 0.6f);
        if (Vector2.Distance(playerMiddle, transform.position) > pickupDistance + 0.5f)
        {
            return;
        }
        if (pickupKind == PickupKind.Mana)
        {
            float manaAdded = PlayerMana.For(playerTransform.gameObject).Gain(giveAmount);
            GameMessage.Show(manaAdded > 0f ? "+" + Mathf.RoundToInt(manaAdded) + " mana" : "Your mana is already full", 1.5f);
        }
        else
        {
            Health playerHealth = playerTransform.GetComponent<Health>();
            if (playerHealth != null)
            {
                int healthAdded = playerHealth.GainHealth(Mathf.RoundToInt(giveAmount));
                GameMessage.Show(healthAdded > 0 ? "+" + healthAdded + " health" : "Your health is already full", 1.5f);
            }
        }
        PlayerMana.PlaySound("PickupChime", 0.7f);
        Destroy(gameObject);
    }
}
