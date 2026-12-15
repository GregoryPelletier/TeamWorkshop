using UnityEngine;

// Every limit in the game in one place: health, mana, spell costs, mana crystals, the golden boss jars,
// the boss reward, how much health each boss has, and how hard the bosses fight.
// Change the numbers on the "Game Limits" file in Assets/Resources/Settings (click it and use the Inspector).
// The game reads them when each level starts.
[CreateAssetMenu(fileName = "Game Limits", menuName = "Dragon's Toll/Game Limits")]
public class GameLimits : ScriptableObject
{
    [Header("Player")]
    [Tooltip("The mage's health at the start of the game (before any boss rewards).")]
    public int playerMaxHealth = 20;
    [Tooltip("The most mana the mage can hold.")]
    public float playerMaxMana = 300f;
    [Tooltip("Mana that comes back by itself every second.")]
    public float manaRefillPerSecond = 1f;
    [Tooltip("Mana the shield costs each time it goes up.")]
    public float shieldManaCost = 1f;
    [Tooltip("Seconds the shield stays up.")]
    public float shieldSeconds = 5f;
    [Tooltip("How far the staff swing reaches past the mage's body (in units).")]
    public float playerStaffReach = 0.6f;

    [Header("Spell Mana Costs")]
    public float fireballCost = 20f;
    public float thunderstormCost = 20f;
    public float frostShatterCost = 20f;
    public float rootCrushCost = 20f;

    [Header("Mana Crystals")]
    [Tooltip("Most mana a crystal from a plain jar, barrel or box gives (it gives half of what the mage is missing, up to this).")]
    public float jarCrystalMostMana = 50f;
    [Tooltip("Most mana a crystal from a beaten enemy gives on Level 1.")]
    public float enemyCrystalMostLevel1 = 25f;
    [Tooltip("Most mana a crystal from a beaten enemy gives on Level 2.")]
    public float enemyCrystalMostLevel2 = 30f;
    [Tooltip("Most mana a crystal from a beaten enemy gives on Level 3.")]
    public float enemyCrystalMostLevel3 = 35f;
    [Tooltip("Most mana a crystal from a beaten enemy gives in the castle.")]
    public float enemyCrystalMostCastle = 40f;
    [Tooltip("Mana the castle furniture and statues give when knocked down.")]
    public float furnitureMana = 25f;

    [Header("Golden Boss Jars")]
    [Tooltip("Golden jars next to each boss.")]
    public int goldenJarsPerBoss = 3;
    [Tooltip("Mana crystals that burst out of each golden jar.")]
    public int crystalsPerGoldenJar = 1;
    [Tooltip("Mana each of those crystals gives (1 crystal of 75 = 75 mana).")]
    public float manaPerGoldenCrystal = 75f;

    [Header("Boss Reward")]
    [Tooltip("Max health the mage gains for beating the boss of Levels 1, 2 and 3.")]
    public int healthRewardPerBoss = 5;

    [Header("Boss Health")]
    public int skeletonMiniBossHealth = 15;
    public int skeletonBossHealth = 40;
    public int fireImpMiniBossHealth = 15;
    public int fireImpBossHealth = 45;
    public int stoneGolemMiniBossHealth = 18;
    public int stoneGolemBossHealth = 50;
    public int dragonHealth = 160;

    [Header("Boss Fighting")]
    [Tooltip("Chance (0 to 1) a boss dodges a hit.")]
    [Range(0f, 1f)] public float bossDodgeChance = 0.45f;
    [Range(0f, 1f)] public float miniBossDodgeChance = 0.4f;
    [Range(0f, 1f)] public float dragonWingBlockChance = 0.25f;
    [Tooltip("Blocked hits it takes to break a boss's guard.")]
    public int bossGuardBreakHits = 5;
    public int miniBossGuardBreakHits = 4;
    [Tooltip("Chance (0 to 1) a blocked hit is answered with a counter strike.")]
    [Range(0f, 1f)] public float bossCounterChance = 0.5f;
    [Range(0f, 1f)] public float miniBossCounterChance = 0.45f;

    [Header("Regular Enemies (not bosses)")]
    [Tooltip("Walking speed: 1 = as set in the level, 0.8 = 20% slower.")]
    public float enemySpeedScale = 0.8f;
    [Tooltip("No regular enemy moves faster than this (units a second). The mage runs at 7.")]
    public float enemyTopSpeed = 2f;
    [Tooltip("How far away an enemy notices the mage: 1 = as set in the level, 0.75 = a quarter closer.")]
    public float enemyNoticeScale = 0.75f;
    [Tooltip("Rest between an enemy's swings and throws: 1 = as set in the level, 1.6 = 60% longer.")]
    public float enemyAttackRestScale = 1.6f;
    [Tooltip("Rest between special moves (pounce, charge, hop, swoop, snap): 1 = as set, 1.6 = 60% longer.")]
    public float enemySpecialMoveRestScale = 1.6f;
    [Tooltip("Chance (0 to 1) an enemy steps back after it swings, which makes it harder to hit.")]
    [Range(0f, 1f)] public float enemyStepBackChance = 0.1f;
    [Tooltip("Most regular enemies that chase the mage at the same time. The others wait until one is beaten. 0 = no limit.")]
    public int enemiesChasingAtOnce = 2;
    [Tooltip("Regular enemies closer than this (sideways, in units) to the one before them are left out of the level, so they are not packed together. Enemies near a boss always stay. 0 = keep them all.")]
    public float enemyMinimumGap = 5f;

    [Header("Level 3 Stone Rain")]
    [Tooltip("Shortest and longest wait between the stones thrown at the mage in Level 3, in seconds.")]
    public float stoneRainShortestGap = 2.5f;
    public float stoneRainLongestGap = 4.5f;
    [Tooltip("Health a stone takes when it hits.")]
    public int stoneRainDamage = 2;

    static GameLimits loadedLimits;

    // The Game Limits file (or these numbers, if the file is missing).
    public static GameLimits Current
    {
        get
        {
            if (loadedLimits == null)
            {
                loadedLimits = Resources.Load<GameLimits>("Settings/Game Limits");
                if (loadedLimits == null)
                {
                    Debug.LogWarning("Game Limits file not found in Assets/Resources/Settings, using the numbers in GameLimits.cs.");
                    loadedLimits = CreateInstance<GameLimits>();
                }
            }
            return loadedLimits;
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

    // The health a boss or mini boss should have, from its name (0 if it is not one of them).
    public int BossHealthFor(Health bossHealth)
    {
        if (bossHealth.GetComponent<DragonBoss>() != null)
        {
            return dragonHealth;
        }
        string bossName = bossHealth.name;
        bool isMini = bossName.ToLower().Contains("mini");
        bool isBoss = bossName.EndsWith("BOSS");
        if (!isMini && !isBoss)
        {
            return 0;
        }
        if (bossName.StartsWith("Skeleton"))
        {
            return isMini ? skeletonMiniBossHealth : skeletonBossHealth;
        }
        if (bossName.StartsWith("FireImp"))
        {
            return isMini ? fireImpMiniBossHealth : fireImpBossHealth;
        }
        if (bossName.StartsWith("StoneGolem"))
        {
            return isMini ? stoneGolemMiniBossHealth : stoneGolemBossHealth;
        }
        return 0;
    }
}
