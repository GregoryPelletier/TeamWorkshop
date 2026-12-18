using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// The Light Orb: press L (or Y on a gamepad) to call a glowing orb of mana that floats beside the mage.
// Every level hides a few secret mana potions next to its jars, barrels and boxes. They cannot be seen or
// picked up until the orb's light finds them. While the orb is out it drifts toward the closest hidden potion,
// and any hidden potion near the orb or the mage appears. A hidden potion gives a faint sparkle now and then
// as a hint. The cost, time and range are on the Player Settings file (Assets/Resources/Settings).
// It is added to the player by code when a level loads, so no level or prefab needs setting up.
public class LightOrb : MonoBehaviour
{
    public float manaCost = 15f;
    public float lastSeconds = 15f;
    public float revealRange = 2.5f;

    // true while the orb is out
    public bool IsLit { get; private set; }

    SpriteRenderer orbPicture;
    SpriteRenderer glowPicture;
    Transform orbTransform;
    float litTime;
    Vector3 orbSpot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Setup()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        SceneManager.sceneLoaded += WhenSceneLoaded;
        AddToPlayer();
    }

    static void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        AddToPlayer();
    }

    static void AddToPlayer()
    {
        PlayerMovement playerMovement = Object.FindAnyObjectByType<PlayerMovement>();
        if (playerMovement == null)
        {
            return;
        }
        if (playerMovement.GetComponent<LightOrb>() == null)
        {
            playerMovement.gameObject.AddComponent<LightOrb>();
        }
    }

    void Start()
    {
        manaCost = PlayerSettings.Current.lightOrbManaCost;
        lastSeconds = PlayerSettings.Current.lightOrbSeconds;
        revealRange = PlayerSettings.Current.lightOrbRevealRange;
        MakeOrb();
        StartCoroutine(HidePotionsSoon());
    }

    // waits a frame so the jars, barrels and boxes are all set up first
    IEnumerator HidePotionsSoon()
    {
        yield return null;
        HidePotions();
    }

    // Puts a hidden potion beside every second jar, barrel or box in the level.
    void HidePotions()
    {
        BreakableProp[] allProps = FindObjectsByType<BreakableProp>();
        System.Array.Sort(allProps, (firstProp, secondProp) => firstProp.transform.position.x.CompareTo(secondProp.transform.position.x));
        int hiddenCount = 0;
        int mostHidden = PlayerSettings.Current.hiddenPotionsPerLevel;
        for (int propIndex = 0; propIndex < allProps.Length; propIndex += 2)
        {
            if (hiddenCount >= mostHidden)
            {
                break;
            }
            Vector3 potionSpot = FindPotionSpot(allProps[propIndex]);
            PowerPickup hiddenPotion = PowerPickup.Drop(PowerPickup.PickupKind.Mana, potionSpot);
            hiddenPotion.StayHidden(PlayerSettings.Current.hiddenPotionMana);
            hiddenCount++;
        }
    }

    // On the ground just beside the prop (whichever side is open), or just above it if both sides are blocked.
    static Vector3 FindPotionSpot(BreakableProp oneProp)
    {
        Vector3 propSpot = oneProp.transform.position;
        Vector3 groundSpot;
        if (GroundBeside(propSpot.x + 0.8f, propSpot.y, out groundSpot))
        {
            return groundSpot;
        }
        if (GroundBeside(propSpot.x - 0.8f, propSpot.y, out groundSpot))
        {
            return groundSpot;
        }
        return propSpot + new Vector3(0f, 0.9f, 0f);
    }

    // Looks straight down from a little above the prop for open ground close to the prop's own height.
    static bool GroundBeside(float spotX, float propY, out Vector3 groundSpot)
    {
        groundSpot = Vector3.zero;
        Vector3 startSpot = new Vector3(spotX, propY + 1f, 0f);
        if (!SpotIsOpen(startSpot))
        {
            return false;
        }
        foreach (RaycastHit2D groundHit in Physics2D.RaycastAll(startSpot, Vector2.down, 2f))
        {
            if (groundHit.collider.isTrigger)
            {
                continue;
            }
            groundSpot = new Vector3(spotX, groundHit.point.y + 0.3f, 0f);
            return SpotIsOpen(groundSpot);
        }
        return false;   // no ground there (the edge of a ledge)
    }

    static bool SpotIsOpen(Vector3 checkSpot)
    {
        foreach (Collider2D foundCollider in Physics2D.OverlapCircleAll(checkSpot, 0.25f))
        {
            if (!foundCollider.isTrigger)
            {
                return false;
            }
        }
        return true;
    }

    void MakeOrb()
    {
        GameObject orbObject = new GameObject("Light Orb");
        orbTransform = orbObject.transform;
        Sprite orbSprite = Resources.Load<Sprite>("HUD/HudLightOrb");
        glowPicture = orbObject.AddComponent<SpriteRenderer>();
        glowPicture.sprite = orbSprite;
        glowPicture.color = new Color(0.6f, 0.85f, 1f, 0.25f);
        EnemyProjectile.DrawInFront(glowPicture);
        GameObject coreObject = new GameObject("Orb Core");
        coreObject.transform.SetParent(orbTransform, false);
        coreObject.transform.localScale = Vector3.one * 0.45f;
        orbPicture = coreObject.AddComponent<SpriteRenderer>();
        orbPicture.sprite = orbSprite;
        EnemyProjectile.DrawInFront(orbPicture);
        orbPicture.sortingOrder = glowPicture.sortingOrder + 1;
        orbTransform.localScale = Vector3.one * 1.2f;
        orbObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (orbTransform != null)
        {
            Destroy(orbTransform.gameObject);
        }
    }

    void Update()
    {
        if (!IsLit && OrbKeyPressed() && Time.timeScale > 0f)
        {
            Health myHealth = GetComponent<Health>();
            bool isDefeated = myHealth != null && myHealth.IsDefeated;
            if (!isDefeated && PlayerMana.For(gameObject).TrySpend(manaCost, "Light Orb"))
            {
                LightUp();
            }
        }
        if (IsLit)
        {
            MoveOrb();
            RevealNearby();
            if (Time.time - litTime >= lastSeconds)
            {
                PutOut();
            }
        }
    }

    bool OrbKeyPressed()
    {
        bool keyPressed = Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame;
        bool padPressed = Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame;
        return keyPressed || padPressed;
    }

    void LightUp()
    {
        IsLit = true;
        litTime = Time.time;
        orbSpot = HomeSpot();
        orbTransform.position = orbSpot;
        orbTransform.gameObject.SetActive(true);
        SparkEffects.Burst(orbSpot, new Color(0.8f, 0.95f, 1f), new Color(0.4f, 0.6f, 1f), 14, 2.5f, 1f, null);
        PlayerMana.PlaySound("SpellPickup", 0.5f);
        PowerPickup closestPotion = PowerPickup.ClosestHidden(transform.position, 40f);
        if (KeyWithin(transform.position, 40f))
        {
            GameMessage.Show("The Light Orb senses the cage key nearby", 2f);
        }
        else if (closestPotion != null)
        {
            GameMessage.Show("The Light Orb senses hidden mana nearby", 2f);
        }
        else
        {
            GameMessage.Show("Nothing hidden close by", 2f);
        }
    }

    void PutOut()
    {
        IsLit = false;
        SparkEffects.Burst(orbTransform.position, new Color(0.8f, 0.95f, 1f), new Color(0.4f, 0.6f, 1f), 8, 1.5f, 0.8f, null);
        orbTransform.gameObject.SetActive(false);
    }

    // just above the mage's shoulder
    Vector3 HomeSpot()
    {
        return transform.position + new Vector3(0.45f, 1.45f, 0f);
    }

    // Floats beside the mage and leans toward the closest hidden potion.
    void MoveOrb()
    {
        float timeLit = Time.time - litTime;
        Vector3 wantedSpot = HomeSpot();
        // leans toward the closest hidden thing: a secret potion or the cage key
        float leanRange = revealRange * 2.5f;
        PowerPickup closestPotion = PowerPickup.ClosestHidden(transform.position, leanRange);
        bool hasTarget = closestPotion != null;
        Vector3 targetSpot = hasTarget ? closestPotion.transform.position : Vector3.zero;
        BossKey hiddenKey = BossKey.Waiting;
        if (hiddenKey != null)
        {
            float keyDistance = Vector2.Distance(transform.position, hiddenKey.transform.position);
            bool keyCloser = !hasTarget || keyDistance < Vector2.Distance(transform.position, targetSpot);
            if (keyDistance <= leanRange && keyCloser)
            {
                hasTarget = true;
                targetSpot = hiddenKey.transform.position;
            }
        }
        if (hasTarget)
        {
            Vector3 towardTarget = targetSpot - wantedSpot;
            wantedSpot += Vector3.ClampMagnitude(towardTarget, 1.4f);
        }
        wantedSpot.y += Mathf.Sin(timeLit * 3f) * 0.12f;
        orbSpot = Vector3.Lerp(orbSpot, wantedSpot, Time.deltaTime * 4f);
        orbTransform.position = orbSpot;

        // the glow pulses, and the orb fades out over its last two seconds
        float timeLeft = lastSeconds - timeLit;
        float fadeShare = Mathf.Clamp01(timeLeft / 2f);
        float pulseAmount = 0.22f + 0.08f * Mathf.Sin(timeLit * 5f);
        glowPicture.color = new Color(0.6f, 0.85f, 1f, pulseAmount * fadeShare);
        orbPicture.color = new Color(1f, 1f, 1f, fadeShare);
        if (Random.value < Time.deltaTime * 6f)
        {
            Vector3 sparkVelocity = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.6f, -0.2f), 0f);
            SparkEffects.MakeSpark(orbSpot, sparkVelocity, new Color(0.75f, 0.9f, 1f, fadeShare), 0.6f, 0.6f, 0.5f, null);
        }
    }

    void RevealNearby()
    {
        PowerPickup nearOrb = PowerPickup.ClosestHidden(orbTransform.position, revealRange * 0.5f);
        if (nearOrb != null)
        {
            nearOrb.Reveal();
        }
        PowerPickup nearMage = PowerPickup.ClosestHidden(transform.position, revealRange);
        if (nearMage != null)
        {
            nearMage.Reveal();
        }
        if (KeyWithin(transform.position, revealRange) || KeyWithin(orbTransform.position, revealRange * 0.5f))
        {
            BossKey.Waiting.LightUp();
        }
    }

    static bool KeyWithin(Vector3 searchSpot, float searchRange)
    {
        BossKey hiddenKey = BossKey.Waiting;
        return hiddenKey != null && Vector2.Distance(searchSpot, hiddenKey.transform.position) <= searchRange;
    }
}
