using UnityEngine;

// The mage's own numbers: health, mana, the shield and the staff.
// Change them on the "Player Settings" file in Assets/Resources/Settings (click it and use the Inspector).
// The game reads them when each level starts.
[CreateAssetMenu(fileName = "Player Settings", menuName = "Dragon's Toll/Player Settings")]
public class PlayerSettings : ScriptableObject
{
    [Header("Health and Mana")]
    [Tooltip("The mage's health at the start of the game (before any boss rewards).")]
    public int playerMaxHealth = 30;
    [Tooltip("The most mana the mage can hold.")]
    public float playerMaxMana = 300f;
    [Tooltip("Mana the mage has when a new game starts in Level 1 (the staff is free, so he starts low and fills up from crystals).")]
    public float playerStartMana = 60f;
    [Tooltip("Mana that comes back by itself every second.")]
    public float manaRefillPerSecond = 1f;

    [Header("After a Hit")]
    [Tooltip("Seconds the mage can't be hurt again after a hit (he flickers see-through while safe).")]
    public float hurtSafeSeconds = 0.5f;

    [Header("Shield")]
    [Tooltip("Mana the shield costs each time it goes up.")]
    public float shieldManaCost = 10f;
    [Tooltip("Seconds the shield stays up.")]
    public float shieldSeconds = 7f;
    [Tooltip("Seconds the shield keeps blocking while the bubble fades out, after its time is up.")]
    public float shieldFadeSeconds = 1f;
    [Tooltip("Seconds after the bubble is gone before the shield can go up again.")]
    public float shieldRestSeconds = 0.3f;

    [Header("Light Orb")]
    [Tooltip("Mana the Light Orb costs (press L, or Y on a gamepad).")]
    public float lightOrbManaCost = 15f;
    [Tooltip("Seconds the Light Orb stays out.")]
    public float lightOrbSeconds = 15f;
    [Tooltip("How close (in units) a hidden potion must be to the mage to show up while the orb is out.")]
    public float lightOrbRevealRange = 2.5f;
    [Tooltip("Most hidden potions in each level (one beside every second jar, barrel or box).")]
    public int hiddenPotionsPerLevel = 4;
    [Tooltip("Mana a hidden potion gives.")]
    public float hiddenPotionMana = 50f;

    [Header("Staff")]
    [Tooltip("How far the staff swing reaches past the mage's body (in units).")]
    public float staffReach = 0.6f;

    static PlayerSettings loadedSettings;

    // The Player Settings file (or these numbers, if the file is missing).
    public static PlayerSettings Current
    {
        get
        {
            if (loadedSettings == null)
            {
                loadedSettings = Resources.Load<PlayerSettings>("Settings/Player Settings");
                if (loadedSettings == null)
                {
                    Debug.LogWarning("Player Settings file not found in Assets/Resources/Settings, using the numbers in PlayerSettings.cs.");
                    loadedSettings = CreateInstance<PlayerSettings>();
                }
            }
            return loadedSettings;
        }
    }
}
