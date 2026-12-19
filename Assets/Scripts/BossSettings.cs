using System.Collections.Generic;
using UnityEngine;

// Every boss and mini boss (health, the damage each of the mage's attacks does to it, and the damage it does
// to the mage), how the bosses fight, the dragon's fire, and the reward for beating a boss.
// Change them on the "Boss Settings" file in Assets/Resources/Settings (click it and use the Inspector).
[CreateAssetMenu(fileName = "Boss Settings", menuName = "Dragon's Toll/Boss Settings")]
public class BossSettings : ScriptableObject
{
    [Header("Bosses and Mini Bosses")]
    [Tooltip("One line for each boss and mini boss. Open a line to see its health, the damage it does to the mage, and the damage each of the mage's attacks does to it.")]
    public List<EnemyEntry> bosses = DefaultBosses();

    [Header("Boss Reward")]
    [Tooltip("Max health the mage gains for beating the boss of Levels 1, 2 and 3.")]
    public int healthRewardPerBoss = 5;

    [Header("Boss Fighting")]
    [Tooltip("Chance (0 to 1) a boss dodges a hit.")]
    [Range(0f, 1f)] public float bossDodgeChance = 0.3f;
    [Range(0f, 1f)] public float miniBossDodgeChance = 0.25f;
    [Tooltip("Chance (0 to 1) the dragon blocks a hit with its wings.")]
    [Range(0f, 1f)] public float dragonWingBlockChance = 0.25f;
    [Tooltip("Blocked hits it takes to break a boss's guard.")]
    public int bossGuardBreakHits = 4;
    public int miniBossGuardBreakHits = 3;
    [Tooltip("Chance (0 to 1) a blocked hit is answered with a counter strike.")]
    [Range(0f, 1f)] public float bossCounterChance = 0.35f;
    [Range(0f, 1f)] public float miniBossCounterChance = 0.3f;

    [Header("Each Boss's Fight (Level 1 easiest, then Level 2, Level 3, the dragon hardest)")]
    [Tooltip("Level 1 skeletons (boss and mini boss): chance to dodge, blocked hits that break the guard, chance to counter.")]
    [Range(0f, 1f)] public float skeletonDodgeChance = 0.12f;
    public int skeletonGuardBreakHits = 2;
    [Range(0f, 1f)] public float skeletonCounterChance = 0.12f;
    [Tooltip("Hits the skeleton boss takes with its bone shield down before it puts the shield back up.")]
    public int skeletonShieldBackAfterHits = 8;
    [Tooltip("Level 2 fire imps.")]
    [Range(0f, 1f)] public float fireImpDodgeChance = 0.25f;
    public int fireImpGuardBreakHits = 3;
    [Range(0f, 1f)] public float fireImpCounterChance = 0.3f;
    [Tooltip("Level 3 stone golems.")]
    [Range(0f, 1f)] public float stoneGolemDodgeChance = 0.3f;
    public int stoneGolemGuardBreakHits = 4;
    [Range(0f, 1f)] public float stoneGolemCounterChance = 0.4f;

    [Header("Dragon's Fire (damage to the mage)")]
    [Tooltip("Each flame of the fire breath.")]
    public int dragonBreathDamage = 3;
    [Tooltip("Each of the three big fireballs it spits.")]
    public int dragonFireballDamage = 1;
    [Tooltip("Each flame that falls from the sky while it flies.")]
    public int dragonFallingFireDamage = 3;

    static BossSettings loadedSettings;

    void OnValidate()
    {
        EnemySettings.ForgetNames();   // boss names may have changed
    }

    // The numbers the levels used before this list was made.
    static List<EnemyEntry> DefaultBosses()
    {
        List<EnemyEntry> defaultList = new List<EnemyEntry>();
        defaultList.Add(new EnemyEntry("Skeleton Mini Boss", "Level 1", 11, 2, 2));
        defaultList.Add(new EnemyEntry("Skeleton BOSS", "Level 1, Castle", 30, 3, 3));
        defaultList.Add(new EnemyEntry("FireImp Mini Boss", "Level 2", 11, 2, 1));
        defaultList.Add(new EnemyEntry("FireImp BOSS", "Level 2, Castle", 34, 3, 1));
        defaultList.Add(new EnemyEntry("StoneGolem Mini Boss", "Level 3", 13, 1, 0));
        defaultList.Add(new EnemyEntry("StoneGolem BOSS", "Level 3, Castle", 38, 2, 1));
        defaultList.Add(new EnemyEntry("Dragon", "Castle (final boss, its fire attacks are below)", 130, 0, 0));
        return defaultList;
    }

    // The Boss Settings file (or these numbers, if the file is missing).
    public static BossSettings Current
    {
        get
        {
            if (loadedSettings == null)
            {
                loadedSettings = Resources.Load<BossSettings>("Settings/Boss Settings");
                if (loadedSettings == null)
                {
                    Debug.LogWarning("Boss Settings file not found in Assets/Resources/Settings, using the numbers in BossSettings.cs.");
                    loadedSettings = CreateInstance<BossSettings>();
                }
            }
            return loadedSettings;
        }
    }
}
