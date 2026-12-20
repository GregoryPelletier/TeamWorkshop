using UnityEngine;

// The player's mana: one pool that every spell takes from.
// It refills slowly over time and from mana crystals (PowerPickup). If a spell costs more than what is left,
// the spell does not happen: the mana bar flashes red, a fizzle plays and a message says how much is needed.
// What is left carries on to the next level (LevelChanger calls CarryToNextLevel). Starting a level again
// after being defeated, or a new game, starts with a full pool.
// It is added to the player by code (PlayerMana.For), so no level or prefab needs setting up.
public class PlayerMana : MonoBehaviour
{
    public float maxMana = 300f;
    [Tooltip("Mana back each second (1 = one mana every second).")]
    public float refillPerSecond = 1f;
    [Tooltip("Seconds after casting before mana starts to refill.")]
    public float refillDelay = 1f;

    public float Mana { get; private set; }
    // the last change, for the HUD: how much (spent is below 0) and when
    public float LastChange { get; private set; }
    public float LastChangeTime { get; private set; } = -100f;
    // when the player last tried a spell without enough mana, for the HUD
    public float LastShortTime { get; private set; } = -100f;

    static float carriedMana = -1f;
    float refillAfter;
    float nextShortMessage;

    // The player's mana pool (made the first time it is asked for).
    public static PlayerMana For(GameObject playerObject)
    {
        PlayerMana playerMana = playerObject.GetComponent<PlayerMana>();
        if (playerMana == null)
        {
            playerMana = playerObject.AddComponent<PlayerMana>();
        }
        return playerMana;
    }

    void Awake()
    {
        maxMana = PlayerSettings.Current.playerMaxMana;   // set in Assets/Resources/Settings/Player Settings
        refillPerSecond = PlayerSettings.Current.manaRefillPerSecond;
        Mana = maxMana;
        string levelName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLower();
        if (levelName.Contains("level1"))
        {
            // Level 1 starts low: the staff costs nothing, and potions fill the mage up as he goes
            Mana = Mathf.Min(maxMana, PlayerSettings.Current.playerStartMana);
        }
        if (carriedMana >= 0f)
        {
            Mana = Mathf.Min(maxMana, carriedMana);
            carriedMana = -1f;
        }
    }

    // Called just before the next level loads, so the mana left comes along.
    public static void CarryToNextLevel()
    {
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            carriedMana = For(playerMovement.gameObject).Mana;
        }
    }

    void Update()
    {
        if (Mana < maxMana && Time.time >= refillAfter)
        {
            Mana = Mathf.Min(maxMana, Mana + refillPerSecond * Time.deltaTime);
        }
    }

    // Takes the mana for a spell. Returns false (and lets the player know) if there is not enough.
    public bool TrySpend(float manaCost, string spellName)
    {
        if (manaCost <= 0f)
        {
            return true;
        }
        if (Mana < manaCost && Health.playerInvincible)
        {
            // invincible: the spell always casts, and the bar still shows the mana going down (to 0 at the least)
            float manaBefore = Mana;
            Mana = 0f;
            refillAfter = Time.time + refillDelay;
            NoteChange(-Mathf.Max(manaBefore, 0.01f));
            return true;
        }
        if (Mana < manaCost)
        {
            LastShortTime = Time.time;
            if (Time.time >= nextShortMessage)
            {
                nextShortMessage = Time.time + 1.5f;
                GameMessage.Show("Not enough mana for " + spellName + " (needs " + Mathf.RoundToInt(manaCost) + ")", 2f);
                PlaySound("ManaFizzle", 0.8f);
            }
            return false;
        }
        Mana -= manaCost;
        refillAfter = Time.time + refillDelay;
        NoteChange(-manaCost);
        CastFlash(spellName);
        return true;
    }

    // A puff of sparks at the wand tip in the spell's colour each time a spell is cast.
    void CastFlash(string spellName)
    {
        Color firstColor = new Color(1f, 0.9f, 0.5f);
        Color secondColor = new Color(1f, 0.4f, 0.1f);   // Fireball
        if (spellName == "Thunderstorm")
        {
            firstColor = new Color(1f, 1f, 0.6f);
            secondColor = new Color(0.5f, 0.7f, 1f);
        }
        else if (spellName == "Frost Shatter")
        {
            firstColor = new Color(0.9f, 0.98f, 1f);
            secondColor = new Color(0.4f, 0.75f, 1f);
        }
        else if (spellName == "Root Crush")
        {
            firstColor = new Color(0.7f, 1f, 0.4f);
            secondColor = new Color(0.25f, 0.6f, 0.15f);
        }
        else if (spellName == "Shield")
        {
            firstColor = new Color(0.8f, 0.95f, 1f);
            secondColor = new Color(0.45f, 0.8f, 1f);
        }
        Transform wandTip = WandBolt.FindWandTip(transform);
        Vector3 flashSpot = wandTip != null ? wandTip.position : transform.position + Vector3.up * 0.35f;
        SparkEffects.Burst(flashSpot, firstColor, secondColor, 12, 2.5f, 0.8f, GetComponent<SpriteRenderer>());
    }

    // Adds mana (from a crystal). Never goes over the max. Returns how much was really added.
    public float Gain(float manaAmount)
    {
        float manaBefore = Mana;
        Mana = Mathf.Min(maxMana, Mana + manaAmount);
        float manaAdded = Mana - manaBefore;
        if (manaAdded > 0f)
        {
            NoteChange(manaAdded);
        }
        return manaAdded;
    }

    void NoteChange(float changeAmount)
    {
        // changes close together add up into one number on the HUD
        if (Time.time - LastChangeTime < 0.6f && Mathf.Sign(changeAmount) == Mathf.Sign(LastChange))
        {
            LastChange += changeAmount;
        }
        else
        {
            LastChange = changeAmount;
        }
        LastChangeTime = Time.time;
    }

    // What a spell costs, read from its caster on the player (0 if this level does not have it).
    public float CostOf(string spellName)
    {
        if (spellName == "Fireball")
        {
            FireballCaster fireballCaster = GetComponent<FireballCaster>();
            return fireballCaster != null ? fireballCaster.manaCost : 0f;
        }
        if (spellName == "Thunderstorm" || spellName == "Rain")
        {
            RainCaster rainCaster = GetComponent<RainCaster>();
            return rainCaster != null ? rainCaster.manaCost : 0f;
        }
        if (spellName == "Frost Shatter")
        {
            FrostCaster frostCaster = GetComponent<FrostCaster>();
            return frostCaster != null ? frostCaster.manaCost : 0f;
        }
        if (spellName == "Shield")
        {
            PlayerShield playerShield = GetComponent<PlayerShield>();
            return playerShield != null ? playerShield.manaCost : 0f;
        }
        if (spellName == "Root Crush")
        {
            RootCaster rootCaster = GetComponent<RootCaster>();
            return rootCaster != null ? rootCaster.manaCost : 0f;
        }
        return 0f;
    }

    // Plays a short sound from Assets/Resources/Sounds at the sound effects volume.
    public static void PlaySound(string soundName, float soundVolume)
    {
        AudioClip soundClip = Resources.Load<AudioClip>("Sounds/" + soundName);
        Camera mainCamera = Camera.main;
        if (soundClip == null || mainCamera == null)
        {
            return;
        }
        AudioSource.PlayClipAtPoint(soundClip, mainCamera.transform.position, soundVolume * SFXVolumeManager.CurrentVolume);
    }
}
