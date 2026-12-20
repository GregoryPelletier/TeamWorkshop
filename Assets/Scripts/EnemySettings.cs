using System.Collections.Generic;
using UnityEngine;

// The player's attacks, so each enemy can take its own damage from each one.
public enum PlayerAttack { Staff, Fireball, ThunderstormRain, LightningBolt, FrostShatter }

// One kind of enemy: its health, the damage it does to the mage, and the damage it takes from each attack.
[System.Serializable]
public class EnemyEntry
{
    [Tooltip("The enemy's name in the level, without its number (Shield Skeleton 3 is Shield Skeleton).")]
    public string enemyName = "";
    [Tooltip("Where it is found (only a note, the game does not use it).")]
    public string foundIn = "";
    [Tooltip("Health it starts with.")]
    public int health = 3;

    [Header("Damage it does to the mage")]
    [Tooltip("Health one of its hits takes from the mage (bites, swings, slams, pounces).")]
    public int hitDamageToMage = 1;
    [Tooltip("Health one of its thrown things takes from the mage. Only used if it throws things (0 if it does not).")]
    public int throwDamageToMage = 0;

    [Header("Damage it takes from the mage")]
    [Tooltip("One staff swing or wand shot.")]
    public float staffDamage = 1f;
    [Tooltip("One Fireball (bigger after Fireball upgrades).")]
    public float fireballDamage = 2f;
    [Tooltip("Each Thunderstorm rain hit (the rain hits many times while the cloud is up).")]
    public float thunderstormRainDamage = 1f;
    [Tooltip("Each Thunderstorm lightning bolt.")]
    public float lightningBoltDamage = 1f;
    [Tooltip("Each Frost Shatter hit (0.5 = two hits take one health point).")]
    public float frostShatterDamage = 0.5f;

    public EnemyEntry()
    {
    }

    public EnemyEntry(string newName, string newFoundIn, int newHealth, int newHitDamage, int newThrowDamage)
    {
        enemyName = newName;
        foundIn = newFoundIn;
        health = newHealth;
        hitDamageToMage = newHitDamage;
        throwDamageToMage = newThrowDamage;
    }

    public float DamageTakenFrom(PlayerAttack playerAttack)
    {
        if (playerAttack == PlayerAttack.Fireball)
        {
            return fireballDamage;
        }
        if (playerAttack == PlayerAttack.ThunderstormRain)
        {
            return thunderstormRainDamage;
        }
        if (playerAttack == PlayerAttack.LightningBolt)
        {
            return lightningBoltDamage;
        }
        if (playerAttack == PlayerAttack.FrostShatter)
        {
            return frostShatterDamage;
        }
        return staffDamage;
    }
}

// Every regular enemy and living piece of castle furniture, one line each, level by level.
// The bosses, mini bosses and the dragon have their own list on Boss Settings (same kind of line).
// Change them on the "Enemy Settings" file in Assets/Resources/Settings (click it and use the Inspector).
// The game puts them on the enemies when each level starts. How enemies move and rest is on Enemy Behavior.
[CreateAssetMenu(fileName = "Enemy Settings", menuName = "Dragon's Toll/Enemy Settings")]
public class EnemySettings : ScriptableObject
{
    public List<EnemyEntry> enemies = DefaultEnemies();

    static EnemySettings loadedSettings;
    Dictionary<string, EnemyEntry> entriesByName;

    // The Enemy Settings file (or the list in DefaultEnemies, if the file is missing).
    public static EnemySettings Current
    {
        get
        {
            if (loadedSettings == null)
            {
                loadedSettings = Resources.Load<EnemySettings>("Settings/Enemy Settings");
                if (loadedSettings == null)
                {
                    Debug.LogWarning("Enemy Settings file not found in Assets/Resources/Settings, using the list in EnemySettings.cs.");
                    loadedSettings = CreateInstance<EnemySettings>();
                }
            }
            return loadedSettings;
        }
    }

    void OnValidate()
    {
        ForgetNames();
    }

    // Names were changed in the Inspector (here or on Boss Settings), so look them up again.
    public static void ForgetNames()
    {
        if (loadedSettings != null)
        {
            loadedSettings.entriesByName = null;
        }
    }

    // The enemy's line on the list, or null if it is not on it (gates, cages, props).
    public EnemyEntry EntryFor(Health enemyHealth)
    {
        if (enemyHealth == null || enemyHealth.team == Team.Player)
        {
            return null;
        }
        if (entriesByName == null)
        {
            entriesByName = new Dictionary<string, EnemyEntry>();
            // bosses first (from Boss Settings), then the regular enemies
            List<EnemyEntry> allEntries = new List<EnemyEntry>(BossSettings.Current.bosses);
            allEntries.AddRange(enemies);
            foreach (EnemyEntry oneEntry in allEntries)
            {
                string entryKey = NameKey(oneEntry.enemyName);
                if (entryKey.Length > 0 && !entriesByName.ContainsKey(entryKey))
                {
                    entriesByName.Add(entryKey, oneEntry);
                }
            }
        }
        string lookupName = enemyHealth.name;
        if (enemyHealth.GetComponent<DragonBoss>() != null)
        {
            lookupName = "Dragon";
        }
        EnemyEntry foundEntry;
        if (entriesByName.TryGetValue(NameKey(lookupName), out foundEntry))
        {
            return foundEntry;
        }
        return null;
    }

    // Letters only, in lower case: "Will o' Wisp 3" and "Will o' Wisp" both become "willowisp".
    static string NameKey(string fullName)
    {
        if (string.IsNullOrEmpty(fullName))
        {
            return "";
        }
        System.Text.StringBuilder keyBuilder = new System.Text.StringBuilder();
        foreach (char oneLetter in fullName.ToLower())
        {
            if (oneLetter >= 'a' && oneLetter <= 'z')
            {
                keyBuilder.Append(oneLetter);
            }
        }
        return keyBuilder.ToString();
    }

    // The numbers the levels used before this file was made.
    static List<EnemyEntry> DefaultEnemies()
    {
        List<EnemyEntry> defaultList = new List<EnemyEntry>();
        defaultList.Add(new EnemyEntry("Shield Skeleton", "Level 1, Castle", 6, 1, 2));
        defaultList.Add(new EnemyEntry("Sword Skeleton", "Level 1", 8, 2, 2));
        defaultList.Add(new EnemyEntry("Biting Plant", "Level 1", 3, 1, 0));
        defaultList.Add(new EnemyEntry("Fairy", "Level 1", 3, 1, 0));
        defaultList.Add(new EnemyEntry("Will o' Wisp", "Level 1", 3, 1, 0));
        defaultList.Add(new EnemyEntry("Wolf", "Level 1", 5, 2, 0));
        defaultList.Add(new EnemyEntry("FireImp Minion", "Level 2, Castle", 6, 1, 1));
        defaultList.Add(new EnemyEntry("Cinder Gargoyle", "Level 2", 5, 1, 0));
        defaultList.Add(new EnemyEntry("Demon Warrior", "Level 2", 8, 2, 0));
        defaultList.Add(new EnemyEntry("Fire Bat", "Level 2", 2, 1, 0));
        defaultList.Add(new EnemyEntry("Magma Cube", "Level 2", 4, 2, 0));
        defaultList.Add(new EnemyEntry("StoneGolem Minion", "Level 3, Castle", 8, 1, 0));
        defaultList.Add(new EnemyEntry("Cave Rat", "Level 3", 3, 1, 0));
        defaultList.Add(new EnemyEntry("Crystal Wisp", "Level 3", 5, 1, 0));
        defaultList.Add(new EnemyEntry("Rock Crow", "Level 3", 3, 1, 0));
        defaultList.Add(new EnemyEntry("Stone Hound", "Level 3", 6, 2, 0));
        defaultList.Add(new EnemyEntry("Thorn Snapper", "Level 3", 4, 1, 0));
        defaultList.Add(new EnemyEntry("Root Snapper", "Level 3", 8, 2, 0));
        defaultList.Add(new EnemyEntry("Castle Wraith", "Castle", 3, 1, 0));
        defaultList.Add(new EnemyEntry("Haunted Knight", "Castle", 8, 2, 0));
        defaultList.Add(new EnemyEntry("Castle Chair", "Castle (living furniture)", 3, 1, 0));
        defaultList.Add(new EnemyEntry("Banquet Table", "Castle (living furniture)", 4, 1, 0));
        defaultList.Add(new EnemyEntry("Reading Table", "Castle (living furniture)", 4, 1, 0));
        defaultList.Add(new EnemyEntry("Bookshelf", "Castle (living furniture, throws books)", 5, 1, 1));
        defaultList.Add(new EnemyEntry("Silver Statue", "Castle (living statue)", 6, 2, 0));
        defaultList.Add(new EnemyEntry("Throne", "Castle (living furniture)", 6, 2, 0));
        return defaultList;
    }
}

// The player's attacks call this so each enemy on Enemy Settings takes its own damage.
public static class PlayerHits
{
    // Hurts an enemy that is on Enemy Settings with its own number for this attack, and returns true.
    // Returns false (and does nothing) for anything not on the list, so the attack uses its normal damage.
    public static bool HitListedEnemy(Health targetHealth, PlayerAttack playerAttack, DamageType damageType, Team attackerTeam, float damageScale)
    {
        if (targetHealth == null || attackerTeam != Team.Player)
        {
            return false;
        }
        EnemyEntry enemyEntry = EnemySettings.Current.EntryFor(targetHealth);
        if (enemyEntry == null)
        {
            return false;
        }
        float hitDamage = enemyEntry.DamageTakenFrom(playerAttack) * damageScale;
        if (hitDamage <= 0f)
        {
            return true;   // set to 0 on Enemy Settings: this attack does not hurt it
        }
        targetHealth.TakePartDamage(hitDamage, damageType, attackerTeam);
        return true;
    }
}
