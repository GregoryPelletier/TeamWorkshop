using UnityEngine;

// The mana crystals the mage picks up: from jars, beaten enemies, castle furniture and the golden boss jars.
// Change them on the "Mana Pickup Settings" file in Assets/Resources/Settings (click it and use the Inspector).
[CreateAssetMenu(fileName = "Mana Pickup Settings", menuName = "Dragon's Toll/Mana Pickup Settings")]
public class ManaPickupSettings : ScriptableObject
{
    [Header("Mana Crystals")]
    [Tooltip("Most mana a crystal from a plain jar, barrel or box gives (it gives half of what the mage is missing, up to this).")]
    public float jarCrystalMostMana = 80f;
    [Tooltip("Most mana a crystal from a beaten enemy gives on Level 1.")]
    public float enemyCrystalMostLevel1 = 40f;
    [Tooltip("Most mana a crystal from a beaten enemy gives on Level 2.")]
    public float enemyCrystalMostLevel2 = 50f;
    [Tooltip("Most mana a crystal from a beaten enemy gives on Level 3.")]
    public float enemyCrystalMostLevel3 = 60f;
    [Tooltip("Most mana a crystal from a beaten enemy gives in the castle.")]
    public float enemyCrystalMostCastle = 70f;
    [Tooltip("Mana the castle furniture and statues give when knocked down.")]
    public float furnitureMana = 40f;

    [Header("Golden Boss Jars")]
    [Tooltip("Golden jars next to each boss.")]
    public int goldenJarsPerBoss = 3;
    [Tooltip("Mana crystals that burst out of each golden jar.")]
    public int crystalsPerGoldenJar = 1;
    [Tooltip("Mana each of those crystals gives (1 crystal of 75 = 75 mana).")]
    public float manaPerGoldenCrystal = 120f;

    static ManaPickupSettings loadedSettings;

    // The Mana Pickup Settings file (or these numbers, if the file is missing).
    public static ManaPickupSettings Current
    {
        get
        {
            if (loadedSettings == null)
            {
                loadedSettings = Resources.Load<ManaPickupSettings>("Settings/Mana Pickup Settings");
                if (loadedSettings == null)
                {
                    Debug.LogWarning("Mana Pickup Settings file not found in Assets/Resources/Settings, using the numbers in ManaPickupSettings.cs.");
                    loadedSettings = CreateInstance<ManaPickupSettings>();
                }
            }
            return loadedSettings;
        }
    }

    // The most mana a beaten enemy's crystal gives on this level.
    public float EnemyCrystalMost(string levelName)
    {
        string lowerName = levelName.ToLower();
        if (lowerName.Contains("level1"))
        {
            return enemyCrystalMostLevel1;
        }
        if (lowerName.Contains("level2"))
        {
            return enemyCrystalMostLevel2;
        }
        if (lowerName.Contains("level3"))
        {
            return enemyCrystalMostLevel3;
        }
        return enemyCrystalMostCastle;
    }
}
