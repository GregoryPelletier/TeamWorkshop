using UnityEngine;

// A gate that blocks the way on. It sinks into the ground and lets the player through when:
//   Need Spell is empty: every creature on the near (left) side of it is defeated, or
//   Need Spell is set:   the player has learned that spell (for example the Thunderstorm from a mini boss).
// While it is shut and the player is close, it shows a message saying what is needed.
public class ArenaGate : MonoBehaviour
{
    [Tooltip("Leave empty to open when every creature before the gate is defeated. Or type a spell name (like Thunderstorm) to open once the player has learned it.")]
    public string needSpell = "";
    [Tooltip("Shown while the gate is shut when Need Spell is set.")]
    public string spellMessage = "Defeat the Mini Boss and pick up its spell to open the gate.";

    [Tooltip("Creatures whose names contain any of these are not counted (the boss waiting inside).")]
    public string[] ignoreNames = { "Mini Boss", "BOSS" };
    [Tooltip("Only creatures this close before the gate count (0 = every creature before it). In the castle a gate left at 0 uses Castle Count Range, so it only waits for the boss group in front of it.")]
    public float countRange = 0f;
    const float castleCountRange = 10f;
    [Tooltip("Tick to open as soon as the boss in front of the gate is beaten (other creatures do not count). The castle's gates do this by themselves.")]
    public bool onlyBoss = false;
    [Tooltip("How close the player has to be to see the message.")]
    public float messageRange = 4f;
    [Tooltip("Seconds the gate takes to sink into the ground.")]
    public float openTime = 1f;
    [Tooltip("Rise up out of the way instead of sinking down (like a castle portcullis).")]
    public bool opensUpward = false;

    [Header("Use something else as the gate (optional)")]
    [Tooltip("Drag in something half buried in the ground (like a tree stump). While the gate is shut, it lifts up out of the ground. When the gate opens, it sinks back down to where it started. The gate's own picture is hidden, but its collider still blocks the way.")]
    public Transform standInLook;

    Vector3 restPosition;
    Vector3 liftedPosition;

    int enemiesLeft = 1;
    bool isOpening;
    float openTimer;
    float nextCheckTime;
    Vector3 closedPosition;
    float gateHeight = 2f;
    SpriteRenderer gateRenderer;
    Collider2D gateCollider;
    Health playerHealth;

    void Start()
    {
        closedPosition = transform.position;
        string levelName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLower();
        if (countRange <= 0f && levelName.Contains("castle"))
        {
            // the castle hall is long: a creature skipped near the start must not keep a gate shut far away
            countRange = castleCountRange;
        }
        if (levelName.Contains("castle"))
        {
            onlyBoss = true;   // in the castle a gate opens when the boss in front of it is beaten
        }
        gateRenderer = GetComponent<SpriteRenderer>();
        gateCollider = GetComponent<Collider2D>();
        if (gateRenderer != null && gateRenderer.sprite != null)
        {
            gateHeight = GateBox().size.y;
        }
        if (standInLook != null)
        {
            LiftStandIn();
        }
    }

    // Where the gate's picture is, even when the picture is switched off.
    Bounds GateBox()
    {
        Bounds pictureBox = gateRenderer.sprite.bounds;
        Vector3 boxCenter = transform.TransformPoint(pictureBox.center);
        Vector3 scaleSize = transform.lossyScale;
        Vector3 boxSize = new Vector3(Mathf.Abs(pictureBox.size.x * scaleSize.x), Mathf.Abs(pictureBox.size.y * scaleSize.y), 1f);
        return new Bounds(boxCenter, boxSize);
    }

    // Lifts the stand in up out of the ground: its top goes up to the gate's top,
    // but never so high that its bottom leaves the ground.
    void LiftStandIn()
    {
        SpriteRenderer standRenderer = standInLook.GetComponent<SpriteRenderer>();
        if (standRenderer == null || gateRenderer == null || gateRenderer.sprite == null)
        {
            standInLook = null;
            return;
        }
        restPosition = standInLook.position;
        Bounds standBox = standRenderer.bounds;
        Bounds gateBox = GateBox();
        float liftToTop = gateBox.max.y - standBox.max.y;
        float liftToGround = gateBox.min.y - standBox.min.y;
        float liftAmount = Mathf.Max(0f, Mathf.Min(liftToTop, liftToGround));
        liftedPosition = restPosition + Vector3.up * liftAmount;
        standInLook.position = liftedPosition;
        gateRenderer.enabled = false;

        // the gate's invisible wall now fits the lifted stand in exactly, so what blocks is what you see
        BoxCollider2D gateBoxCollider = gateCollider as BoxCollider2D;
        if (gateBoxCollider != null)
        {
            Bounds liftedBox = standBox;
            liftedBox.center = liftedBox.center + Vector3.up * liftAmount;
            Vector3 scaleSize = transform.lossyScale;
            gateBoxCollider.offset = transform.InverseTransformPoint(liftedBox.center);
            gateBoxCollider.size = new Vector2(liftedBox.size.x / Mathf.Abs(scaleSize.x), liftedBox.size.y / Mathf.Abs(scaleSize.y));
        }
    }

    void Update()
    {
        if (isOpening)
        {
            openTimer += Time.deltaTime;
            float openShare = Mathf.Clamp01(openTimer / openTime);
            if (standInLook != null)
            {
                // the stand in sinks back down to where it started
                standInLook.position = Vector3.Lerp(liftedPosition, restPosition, openShare);
            }
            Vector3 openWay = opensUpward ? Vector3.up : Vector3.down;
            transform.position = closedPosition + openWay * gateHeight * openShare;
            if (gateRenderer != null)
            {
                Color gateColor = gateRenderer.color;
                gateColor.a = 1f - openShare;
                gateRenderer.color = gateColor;
            }
            if (openShare >= 1f)
            {
                gameObject.SetActive(false);
            }
            return;
        }
        if (Time.time < nextCheckTime)
        {
            return;
        }
        nextCheckTime = Time.time + 0.25f;
        if (string.IsNullOrEmpty(needSpell))
        {
            enemiesLeft = CountEnemies();
        }
        else
        {
            enemiesLeft = PlayerHasSpell() ? 0 : 1;
        }
        if (enemiesLeft == 0)
        {
            isOpening = true;
            if (gateCollider != null)
            {
                gateCollider.enabled = false;
            }
        }
    }

    int CountEnemies()
    {
        int foundCount = 0;
        foreach (Health oneHealth in Health.All)
        {
            if (oneHealth == null || oneHealth.team != Team.Enemy || oneHealth.IsDefeated)
            {
                continue;
            }
            if (oneHealth.transform.position.x >= closedPosition.x || IsIgnored(oneHealth.name))
            {
                continue;
            }
            if (countRange > 0f && closedPosition.x - oneHealth.transform.position.x > countRange)
            {
                continue;   // too far back to count for this gate
            }
            if (onlyBoss && !oneHealth.name.ToLower().Contains("boss"))
            {
                continue;   // only the boss counts
            }
            foundCount++;
        }
        return foundCount;
    }

    bool PlayerHasSpell()
    {
        SpellTracker spellTracker = FindFirstObjectByType<SpellTracker>();
        if (spellTracker == null)
        {
            return false;
        }
        int spellSlot = spellTracker.SlotOf(needSpell);
        return spellTracker.IsKept(needSpell) || (spellSlot >= 0 && spellTracker.SpellNameIfUnlocked(spellSlot) == needSpell);
    }

    bool IsIgnored(string enemyName)
    {
        foreach (string skipName in ignoreNames)
        {
            if (enemyName.Contains(skipName))
            {
                return true;
            }
        }
        return false;
    }

    Health FindPlayer()
    {
        if (playerHealth != null)
        {
            return playerHealth;
        }
        foreach (Health oneHealth in Health.All)
        {
            if (oneHealth != null && oneHealth.team == Team.Player)
            {
                playerHealth = oneHealth;
            }
        }
        return playerHealth;
    }

    void OnGUI()
    {
        if (isOpening)
        {
            return;
        }
        Health targetPlayer = FindPlayer();
        if (targetPlayer == null)
        {
            return;
        }
        float playerGap = Mathf.Abs(targetPlayer.transform.position.x - closedPosition.x);
        if (playerGap > messageRange)
        {
            return;
        }
        string gateMessage = "The gate is shut. Defeat every creature to open it: " + enemiesLeft + " left";
        if (onlyBoss)
        {
            gateMessage = "The gate is shut. Defeat the boss to open it.";
        }
        if (!string.IsNullOrEmpty(needSpell))
        {
            gateMessage = spellMessage;
        }
        int fontSize = ScreenText.SizeFor(0.035f);
        Rect textArea = new Rect(0f, Screen.height * 0.14f, Screen.width, Screen.height * 0.08f);
        ScreenText.Draw(textArea, gateMessage, fontSize, TextAnchor.MiddleCenter, Color.white, true);
    }
}
