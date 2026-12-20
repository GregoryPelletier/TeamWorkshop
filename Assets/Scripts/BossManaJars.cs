using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Four special golden mana jars stand near every boss (the boss of each level, the returning bosses
// in the castle, and the dragon), back where the fight starts. Kneel next to one (Down arrow, S or C)
// and it opens: out comes its mana (the numbers are in Mana Pickup Settings). Shots and spells fly
// straight past them, so one is never broken by accident. They glow gold and sparkle so they are easy
// to spot, and stand on solid ground, never inside a cage or a stump. It makes itself (nothing is added by hand).
public class BossManaJars : MonoBehaviour
{
    // set in Assets/Resources/Settings/Mana Pickup Settings
    static int JarsPerBoss
    {
        get
        {
            return ManaPickupSettings.Current.goldenJarsPerBoss;
        }
    }

    static BossManaJars jarsInstance;

    readonly List<Health> waitingBosses = new List<Health>();
    Sprite jarSprite;
    SpriteRenderer jarTemplate;
    float jarHeight = 0.45f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void MakeJars()
    {
        if (jarsInstance != null)
        {
            return;
        }
        GameObject jarsObject = new GameObject("Boss Mana Jars");
        DontDestroyOnLoad(jarsObject);
        jarsInstance = jarsObject.AddComponent<BossManaJars>();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += WhenSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
    }

    void Start()
    {
        FindBosses();
    }

    void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        FindBosses();
    }

    void FindBosses()
    {
        waitingBosses.Clear();
        jarSprite = null;
        if (!SceneManager.GetActiveScene().name.StartsWith("Level"))
        {
            return;
        }
        foreach (Health oneHealth in FindObjectsByType<Health>(FindObjectsInactive.Include))
        {
            bool isBoss = oneHealth.team == Team.Enemy && (oneHealth.name.EndsWith("BOSS") || oneHealth.GetComponent<DragonBoss>() != null);
            if (isBoss)
            {
                waitingBosses.Add(oneHealth);
            }
        }
        // the level's own jar picture, so the special jars match the level
        foreach (SpriteRenderer oneRenderer in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
        {
            if (oneRenderer.name.StartsWith("Breakable Jar") && oneRenderer.sprite != null)
            {
                jarSprite = oneRenderer.sprite;
                jarTemplate = oneRenderer;
                jarHeight = oneRenderer.bounds.size.y * 1.2f;   // a little bigger than the plain jars
                break;
            }
        }
    }

    // A boss that starts switched off (the dragon outside the castle) gets its jars once it shows up.
    void Update()
    {
        for (int bossIndex = waitingBosses.Count - 1; bossIndex >= 0; bossIndex--)
        {
            Health oneBoss = waitingBosses[bossIndex];
            if (oneBoss == null)
            {
                waitingBosses.RemoveAt(bossIndex);
                continue;
            }
            if (!oneBoss.gameObject.activeInHierarchy)
            {
                continue;
            }
            waitingBosses.RemoveAt(bossIndex);
            PlaceJarsNear(oneBoss);
        }
    }

    void PlaceJarsNear(Health bossHealth)
    {
        Bounds bossBox = bossHealth.BodyBounds();
        // keep clear of the boss's cage (anything locked with a key that holds this boss)
        float clearEdge = bossBox.min.x;
        foreach (Health oneHealth in Health.All)
        {
            if (oneHealth != null && oneHealth.holding == bossHealth)
            {
                clearEdge = Mathf.Min(clearEdge, oneHealth.BodyBounds().min.x);
            }
        }
        float feetHeight = bossBox.min.y;
        if (bossHealth.GetComponent<DragonBoss>() != null)
        {
            feetHeight = FindFeet(bossBox.center.x, bossBox.center.y);
        }
        // The jars stand back where the fight starts, behind the mage while he faces the boss, so his
        // spells fly away from them. They stay closer than the distance at which the boss heals.
        float bossX = bossHealth.transform.position.x;
        float nearX = Mathf.Min(bossX - 6.5f, Mathf.Min(bossBox.min.x, clearEdge) - 2.5f);
        float farX = bossX - (BossFightReset.HealDistance - 0.8f);
        if (farX > nearX - 2.4f)
        {
            farX = nearX - 3.2f;   // a very wide boss (the dragon): just keep a row of jars back from it
        }
        // never behind a gate that stands between them and the boss
        foreach (ArenaGate oneGate in FindObjectsByType<ArenaGate>())
        {
            float gateX = oneGate.transform.position.x;
            if (gateX < nearX && gateX + 0.8f > farX)
            {
                farX = gateX + 0.8f;
            }
        }
        int jarsPlaced = 0;
        float spotX = nearX;
        for (int tryCount = 0; tryCount < 24 && jarsPlaced < JarsPerBoss && spotX >= farX - 2f; tryCount++)
        {
            float groundHeight;
            if (FindGround(spotX, feetHeight, out groundHeight) && RoomForJar(spotX, groundHeight))
            {
                MakeJar(new Vector3(spotX, groundHeight, 0f));
                jarsPlaced = jarsPlaced + 1;
                spotX = spotX - 0.8f;
            }
            else
            {
                spotX = spotX - 0.3f;
            }
        }
    }

    float FindFeet(float spotX, float startHeight)
    {
        float groundHeight;
        if (FindGround(spotX, startHeight, out groundHeight))
        {
            return groundHeight;
        }
        return startHeight;
    }

    // The ground under a spot, looking down from a little above the boss's feet.
    bool FindGround(float spotX, float nearHeight, out float groundHeight)
    {
        groundHeight = nearHeight;
        RaycastHit2D[] rayHits = Physics2D.RaycastAll(new Vector2(spotX, nearHeight + 1.2f), Vector2.down, 3f);
        float bestHeight = float.NegativeInfinity;
        foreach (RaycastHit2D rayHit in rayHits)
        {
            if (rayHit.collider == null || rayHit.collider.isTrigger || rayHit.collider.GetComponentInParent<Health>() != null)
            {
                continue;
            }
            if (rayHit.point.y > bestHeight)
            {
                bestHeight = rayHit.point.y;
            }
        }
        if (float.IsNegativeInfinity(bestHeight) || Mathf.Abs(bestHeight - nearHeight) > 0.6f)
        {
            return false;   // no ground, or a stump or a drop: not here
        }
        groundHeight = bestHeight;
        return true;
    }

    // Nothing solid (a stump, a wall) where the jar would stand.
    bool RoomForJar(float spotX, float groundHeight)
    {
        Collider2D[] inTheWay = Physics2D.OverlapBoxAll(new Vector2(spotX, groundHeight + 0.35f), new Vector2(0.45f, 0.5f), 0f);
        foreach (Collider2D oneCollider in inTheWay)
        {
            if (!oneCollider.isTrigger && oneCollider.GetComponentInParent<Health>() == null)
            {
                return false;
            }
        }
        return true;
    }

    void MakeJar(Vector3 groundSpot)
    {
        GameObject jarObject = new GameObject("Special Mana Jar");
        SpriteRenderer jarRenderer = jarObject.AddComponent<SpriteRenderer>();
        jarRenderer.sprite = jarSprite != null ? jarSprite : Resources.Load<Sprite>("HUD/HudManaPotion");
        jarRenderer.sortingOrder = 5;
        if (jarTemplate != null)
        {
            // lit and layered the same way as the level's plain jars
            jarRenderer.sharedMaterial = jarTemplate.sharedMaterial;
            jarRenderer.sortingLayerID = jarTemplate.sortingLayerID;
            jarRenderer.sortingOrder = jarTemplate.sortingOrder;
            jarRenderer.color = jarTemplate.color;
        }
        float wantHeight = Mathf.Clamp(jarHeight, 0.3f, 0.6f);
        float spriteHeight = jarRenderer.sprite != null ? jarRenderer.sprite.bounds.size.y : 1f;
        float jarScale = wantHeight / Mathf.Max(0.01f, spriteHeight);
        jarObject.transform.localScale = new Vector3(jarScale, jarScale, 1f);
        float bottomOffset = jarRenderer.sprite != null ? -jarRenderer.sprite.bounds.min.y * jarScale : 0f;
        jarObject.transform.position = new Vector3(groundSpot.x, groundSpot.y + bottomOffset, 0f);
        jarObject.AddComponent<SpecialManaJar>();   // no Health and no collider: shots and spells pass straight by

        // a soft golden glow around it, so it stands out from the plain jars
        GameObject glowObject = new GameObject("Jar Glow");
        glowObject.transform.SetParent(jarObject.transform, false);
        glowObject.transform.position = jarRenderer.bounds.center;
        SpriteRenderer glowRenderer = glowObject.AddComponent<SpriteRenderer>();
        glowRenderer.sprite = SparkEffects.DotSprite();
        glowRenderer.sharedMaterial = jarRenderer.sharedMaterial;
        glowRenderer.sortingLayerID = jarRenderer.sortingLayerID;
        glowRenderer.sortingOrder = jarRenderer.sortingOrder + 1;   // a faint golden haze over the jar
        float glowSize = wantHeight * 2.6f / Mathf.Max(0.01f, glowRenderer.sprite.bounds.size.x * jarScale);
        glowObject.transform.localScale = new Vector3(glowSize, glowSize, 1f);
    }
}

// A golden jar that opens when the mage kneels next to it, dropping its mana crystals (set in Mana Pickup Settings).
public class SpecialManaJar : MonoBehaviour
{
    static bool toldHowToOpen;
    PlayerMovement playerMovement;

    // set in Assets/Resources/Settings/Mana Pickup Settings
    static int CrystalCount
    {
        get
        {
            return ManaPickupSettings.Current.crystalsPerGoldenJar;
        }
    }

    static float ManaEach
    {
        get
        {
            return ManaPickupSettings.Current.manaPerGoldenCrystal;
        }
    }

    SpriteRenderer jarPicture;
    float nextSparkleTime;
    SpriteRenderer jarGlow;

    void Start()
    {
        jarPicture = GetComponent<SpriteRenderer>();
        Transform glowTransform = transform.Find("Jar Glow");
        jarGlow = glowTransform != null ? glowTransform.GetComponent<SpriteRenderer>() : null;
        playerMovement = FindAnyObjectByType<PlayerMovement>();
    }

    void Update()
    {
        if (playerMovement != null && jarPicture != null)
        {
            Collider2D mageBody = playerMovement.GetComponent<Collider2D>();
            Bounds reachBox = jarPicture.bounds;
            reachBox.Expand(new Vector3(0.5f, 0.4f, 10f));
            bool mageNear = mageBody != null && reachBox.Intersects(mageBody.bounds);
            if (mageNear && playerMovement.IsCrouching)
            {
                Burst();
                return;
            }
            if (mageNear && !toldHowToOpen)
            {
                toldHowToOpen = true;
                GameMessage.Show("Golden jar! Kneel next to it (Down arrow, S or C) to open it.", 3.5f);
            }
        }
        if (jarGlow != null)
        {
            float pulseAmount = 0.6f + 0.2f * Mathf.Sin(Time.time * 3f);
            jarGlow.color = new Color(1f, 0.88f, 0.35f, pulseAmount);
        }
        if (Time.time < nextSparkleTime || jarPicture == null)
        {
            return;
        }
        nextSparkleTime = Time.time + Random.Range(0.25f, 0.6f);
        Bounds jarBox = jarPicture.bounds;
        Vector3 sparkleSpot = new Vector3(Random.Range(jarBox.min.x, jarBox.max.x), Random.Range(jarBox.center.y, jarBox.max.y), 0f);
        SparkEffects.MakeSpark(sparkleSpot, new Vector3(0f, 0.5f, 0f), new Color(1f, 0.9f, 0.5f, 0.9f), 0.5f, 0.5f, 0f, jarPicture);
    }

    void Burst()
    {
        Vector3 jarMiddle = jarPicture != null ? jarPicture.bounds.center : transform.position;
        for (int crystalNumber = 0; crystalNumber < CrystalCount; crystalNumber++)
        {
            PowerPickup manaCrystal = PowerPickup.Drop(PowerPickup.PickupKind.Mana, jarMiddle);
            manaCrystal.growsWithNeed = false;
            manaCrystal.giveAmount = ManaEach;
            manaCrystal.lastsFor = 0f;   // they stay until picked up
        }
        SparkEffects.Burst(jarMiddle, new Color(1f, 0.9f, 0.4f), new Color(0.4f, 0.6f, 1f), 18, 3f, 1f, jarPicture);
        PlayerMana.PlaySound("CrateBreak", 0.8f);
        PlayerMana.PlaySound("SpellPickup", 0.5f);
        Destroy(gameObject);
    }
}
