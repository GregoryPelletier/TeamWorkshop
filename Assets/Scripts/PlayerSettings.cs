using UnityEngine;

// The mage's own numbers: health, mana, the shield and the staff.
// Change them on the "Player Settings" file in Assets/Resources/Settings (click it and use the Inspector).
// The game reads them when each level starts.
[CreateAssetMenu(fileName = "Player Settings", menuName = "Dragon's Toll/Player Settings")]
public class PlayerSettings : ScriptableObject
{
    [Header("Health and Mana")]
    [Tooltip("The mage's health at the start of the game (before any boss rewards).")]
    public int playerMaxHealth = 20;
    [Tooltip("The most mana the mage can hold.")]
    public float playerMaxMana = 300f;
    [Tooltip("Mana that comes back by itself every second.")]
    public float manaRefillPerSecond = 1f;

    [Header("Shield")]
    [Tooltip("Mana the shield costs each time it goes up.")]
    public float shieldManaCost = 5f;
    [Tooltip("Seconds the shield stays up.")]
    public float shieldSeconds = 7f;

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
