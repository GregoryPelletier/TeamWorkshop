using UnityEngine;

// A glowing mana crystal or heart lying in the level. Walk into it to get mana (or health) back,
// never more than the max. Every beaten enemy drops a crystal, and breakable crates and
// jars (BreakableProp) drop them too. Made by code with PowerPickup.Drop, so it needs no prefab.
public class PowerPickup : MonoBehaviour
{
    public enum PickupKind { Mana, Health }

    public PickupKind pickupKind = PickupKind.Mana;
    [Tooltip("Mana (or health points) it gives. Mana crystals that grow with need work it out when picked up.")]
    public float giveAmount = 10f;
    [Tooltip("Tick for a mana crystal that gives more the emptier the player's mana is (see ManaForNeed).")]
    public bool growsWithNeed = true;
    [Tooltip("Most mana a crystal that grows with need can give (0 = no limit). Crystals from beaten enemies get the level's limit.")]
    public float mostMana = 0f;
    public float pickupDistance = 0.6f;
    [Tooltip("Seconds before it fades away (0 = it stays).")]
    public float lastsFor = 25f;

    // The mana a crystal gives when picked up: half of what the player is missing, but never under 5.
    // Nearly empty (100 missing) gives 50, half full gives 25, nearly full gives 5.
    public static float ManaForNeed(PlayerMana playerMana)
    {
        float missingMana = playerMana.maxMana - playerMana.Mana;
        return Mathf.Max(5f, Mathf.Round(missingMana * 0.5f));
    }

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

    // The most mana a crystal from a beaten enemy gives in this level: 40 in the castle, and 5 less
    // for each level before it (35 in Level 3, 30 in Level 2, 25 in Level 1).
    public static float KillManaLimit()
    {
        string levelName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLower();
        if (levelName.Contains("level1"))
        {
            return 25f;
        }
        if (levelName.Contains("level2"))
        {
            return 30f;
        }
        if (levelName.Contains("level3"))
        {
            return 35f;
        }
        return 40f;
    }

    // Called by Health when an enemy is beaten: every beaten enemy drops a mana crystal.
    public static void MaybeDropFrom(Health beatenEnemy)
    {
        if (beatenEnemy.GetComponent<LivingDecoration>() != null)
        {
            return;   // living furniture gives its own 25 mana when it goes back to sleep
        }
        PowerPickup manaCrystal = Drop(PickupKind.Mana, beatenEnemy.transform.position + Vector3.up * 0.6f);
        manaCrystal.mostMana = KillManaLimit();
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
            PlayerMana playerMana = PlayerMana.For(playerTransform.gameObject);
            float manaToGive = growsWithNeed ? ManaForNeed(playerMana) : giveAmount;
            if (growsWithNeed && mostMana > 0f)
            {
                manaToGive = Mathf.Min(manaToGive, mostMana);
            }
            float manaAdded = playerMana.Gain(manaToGive);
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
