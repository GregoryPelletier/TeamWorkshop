using UnityEngine;

// How regular enemies (not bosses) move, notice the mage and rest between attacks, and how many there are.
// Change them on the "Enemy Behavior" file in Assets/Resources/Settings (click it and use the Inspector).
[CreateAssetMenu(fileName = "Enemy Behavior", menuName = "Dragon's Toll/Enemy Behavior")]
public class EnemyBehavior : ScriptableObject
{
    [Header("Moving")]
    [Tooltip("Walking speed: 1 = as set in the level, 0.8 = 20% slower.")]
    public float enemySpeedScale = 0.8f;
    [Tooltip("No regular enemy moves faster than this (units a second). The mage runs at 7.")]
    public float enemyTopSpeed = 2f;
    [Tooltip("How far away an enemy notices the mage: 1 = as set in the level, 0.75 = a quarter closer.")]
    public float enemyNoticeScale = 0.75f;

    [Header("Attacking")]
    [Tooltip("Rest between an enemy's swings and throws: 1 = as set in the level, 1.6 = 60% longer.")]
    public float enemyAttackRestScale = 1.6f;
    [Tooltip("Rest between special moves (pounce, charge, hop, swoop, snap): 1 = as set, 1.6 = 60% longer.")]
    public float enemySpecialMoveRestScale = 1.6f;
    [Tooltip("Chance (0 to 1) an enemy steps back after it swings, which makes it harder to hit.")]
    [Range(0f, 1f)] public float enemyStepBackChance = 0.1f;

    [Header("How Many")]
    [Tooltip("Most regular enemies that chase the mage at the same time. The others wait until one is beaten. 0 = no limit.")]
    public int enemiesChasingAtOnce = 2;
    [Tooltip("Regular enemies closer than this (sideways, in units) to the one before them are left out of the level, so they are not packed together. Enemies near a boss always stay. 0 = keep them all.")]
    public float enemyMinimumGap = 5f;

    static EnemyBehavior loadedSettings;

    // The Enemy Behavior file (or these numbers, if the file is missing).
    public static EnemyBehavior Current
    {
        get
        {
            if (loadedSettings == null)
            {
                loadedSettings = Resources.Load<EnemyBehavior>("Settings/Enemy Behavior");
                if (loadedSettings == null)
                {
                    Debug.LogWarning("Enemy Behavior file not found in Assets/Resources/Settings, using the numbers in EnemyBehavior.cs.");
                    loadedSettings = CreateInstance<EnemyBehavior>();
                }
            }
            return loadedSettings;
        }
    }
}
