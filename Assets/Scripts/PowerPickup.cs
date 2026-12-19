using System.Collections.Generic;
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
    // Its Most Mana caps it (jars give at most 50, beaten enemies get the level's limit).
    public static float ManaForNeed(PlayerMana playerMana)
    {
        float missingMana = playerMana.maxMana - playerMana.Mana;
        return Mathf.Max(5f, Mathf.Round(missingMana * 0.5f));
    }

    // secret potions that only show up in the Light Orb's light (see LightOrb)
    static readonly List<PowerPickup> hiddenPotions = new List<PowerPickup>();
    bool isHidden;
    float nextHint;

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

    // The most mana a crystal from a beaten enemy gives in this level (see Mana Pickup Settings).
    public static float KillManaLimit()
    {
        string levelName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        return ManaPickupSettings.Current.EnemyCrystalMost(levelName);   // set in Assets/Resources/Settings/Mana Pickup Settings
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

    float dropSpotX;
    float dropSpotY;

    void Start()
    {
        bornTime = Time.time;
        dropSpotX = transform.position.x;
        dropSpotY = transform.position.y;
        pickupPicture = gameObject.AddComponent<SpriteRenderer>();
        pickupPicture.sprite = Resources.Load<Sprite>(pickupKind == PickupKind.Mana ? "HUD/HudManaPotion" : "HUD/HudHeart");
        EnemyProjectile.DrawInFront(pickupPicture);   // in front of the ground and plants, so it is never lost behind them
        pickupPicture.enabled = !isHidden;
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

    // Makes this a secret potion: it floats here unseen until the Light Orb finds it, and gives this much mana.
    public void StayHidden(float hiddenMana)
    {
        isHidden = true;
        growsWithNeed = false;
        giveAmount = hiddenMana;
        lastsFor = 0f;
        flyVelocity = Vector3.zero;
        hiddenPotions.Add(this);
    }

    // The Light Orb found it: it sparkles into view and can be picked up.
    public void Reveal()
    {
        if (!isHidden)
        {
            return;
        }
        isHidden = false;
        hiddenPotions.Remove(this);
        if (pickupPicture != null)
        {
            pickupPicture.enabled = true;
        }
        SparkEffects.Burst(transform.position, new Color(0.8f, 0.95f, 1f), new Color(0.4f, 0.6f, 1f), 16, 2.5f, 1f, null);
        PlayerMana.PlaySound("SpellPickup", 0.6f);
        GameMessage.Show("Hidden mana found!", 1.5f);
    }

    // The closest hidden potion within this distance (or null).
    public static PowerPickup ClosestHidden(Vector3 searchSpot, float searchRange)
    {
        PowerPickup closestPotion = null;
        float closestDistance = searchRange;
        foreach (PowerPickup onePotion in hiddenPotions)
        {
            if (onePotion == null)
            {
                continue;
            }
            float potionDistance = Vector2.Distance(searchSpot, onePotion.transform.position);
            if (potionDistance <= closestDistance)
            {
                closestDistance = potionDistance;
                closestPotion = onePotion;
            }
        }
        return closestPotion;
    }

    void OnDestroy()
    {
        hiddenPotions.Remove(this);
    }

    void Update()
    {
        if (isHidden)
        {
            // only a faint sparkle now and then gives it away
            if (Time.time >= nextHint)
            {
                nextHint = Time.time + Random.Range(2f, 4f);
                Vector3 hintSpot = transform.position + (Vector3)(Random.insideUnitCircle * 0.2f);
                SparkEffects.MakeSpark(hintSpot, new Vector3(0f, 0.3f, 0f), new Color(0.7f, 0.85f, 1f, 0.45f), 0.8f, 0.5f, 0f, null);
            }
            return;
        }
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

    // Pops up, then falls and lands on top of the solid floor below (never inside it or behind a trigger area).
    void FallToGround()
    {
        flyVelocity.y -= 14f * Time.deltaTime;
        Vector3 nextSpot = transform.position + flyVelocity * Time.deltaTime;
        // it bumps off walls and ceilings instead of flying into them (and getting lost inside)
        if (FloorFinder.IsSolidAt(nextSpot) && !FloorFinder.IsSolidAt(transform.position))
        {
            flyVelocity.x = 0f;
            flyVelocity.y = Mathf.Min(flyVelocity.y, 0f);
            nextSpot = transform.position + flyVelocity * Time.deltaTime;
        }
        if (flyVelocity.y < 0f)
        {
            float floorHeight;
            bool hasFloor = FloorFinder.FindFloor(new Vector2(nextSpot.x, transform.position.y + 0.3f), 40f, out floorHeight);
            if (hasFloor && nextSpot.y <= floorHeight)
            {
                landed = true;
                restSpot = new Vector3(nextSpot.x, floorHeight, 0f);
                return;
            }
        }
        transform.position = nextSpot;
        // still falling after a few seconds (no floor under it): put it back on the floor where it was dropped
        if (Time.time - bornTime > 3f)
        {
            float startFloor;
            landed = true;
            restSpot = FloorFinder.FindFloor(new Vector2(dropSpotX, dropSpotY + 0.5f), 40f, out startFloor) ? new Vector3(dropSpotX, startFloor, 0f) : new Vector3(dropSpotX, dropSpotY, 0f);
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
