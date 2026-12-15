using UnityEngine;
using UnityEngine.SceneManagement;

// Puts the numbers from the Game Limits file (Assets/Resources/Settings) into the level each time one loads:
// the spell costs, the shield, and every boss's health. (Mana, the mage's health, crystals, jars, the reward
// and the boss fighting numbers are read straight from Game Limits by their own scripts.)
// It makes itself (nothing is added to the levels by hand).
public class GameLimitsApplier : MonoBehaviour
{
    static GameLimitsApplier applierInstance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void MakeApplier()
    {
        if (applierInstance != null)
        {
            return;
        }
        GameObject applierObject = new GameObject("Game Limits Applier");
        DontDestroyOnLoad(applierObject);
        applierInstance = applierObject.AddComponent<GameLimitsApplier>();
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
        ApplyLimits();
    }

    void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        ApplyLimits();
    }

    void ApplyLimits()
    {
        GameLimits gameLimits = GameLimits.Current;
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            GameObject playerObject = playerMovement.gameObject;
            FireballCaster fireballCaster = playerObject.GetComponent<FireballCaster>();
            if (fireballCaster != null)
            {
                fireballCaster.manaCost = gameLimits.fireballCost;
            }
            RainCaster rainCaster = playerObject.GetComponent<RainCaster>();
            if (rainCaster != null)
            {
                rainCaster.manaCost = gameLimits.thunderstormCost;
            }
            FrostCaster frostCaster = playerObject.GetComponent<FrostCaster>();
            if (frostCaster != null)
            {
                frostCaster.manaCost = gameLimits.frostShatterCost;
            }
            RootCaster rootCaster = playerObject.GetComponent<RootCaster>();
            if (rootCaster != null)
            {
                rootCaster.manaCost = gameLimits.rootCrushCost;
            }
            MeleeAttack playerStaff = playerObject.GetComponent<MeleeAttack>();
            if (playerStaff != null)
            {
                playerStaff.reach = gameLimits.playerStaffReach;
            }
            PlayerShield playerShield = playerObject.GetComponent<PlayerShield>();
            if (playerShield != null)
            {
                playerShield.manaCost = gameLimits.shieldManaCost;
                playerShield.holdSeconds = gameLimits.shieldSeconds;
            }
        }
        SpaceOutEnemies(gameLimits.enemyMinimumGap);
        foreach (Health oneHealth in FindObjectsByType<Health>(FindObjectsInactive.Include))
        {
            if (oneHealth.team != Team.Enemy)
            {
                continue;
            }
            int wantedHealth = gameLimits.BossHealthFor(oneHealth);
            if (wantedHealth > 0)
            {
                oneHealth.maxHealth = wantedHealth;
                oneHealth.RefillHealth();
            }
        }
    }

    // Leaves out regular enemies that stand too close to the one before them (left to right), so the level
    // is not packed with enemies. Bosses, mini bosses, the dragon, living furniture and anything near a boss stay.
    void SpaceOutEnemies(float minimumGap)
    {
        if (minimumGap <= 0f)
        {
            return;
        }
        System.Collections.Generic.List<ChaseAI> regularEnemies = new System.Collections.Generic.List<ChaseAI>();
        System.Collections.Generic.List<float> bossSpots = new System.Collections.Generic.List<float>();
        foreach (ChaseAI oneChaser in FindObjectsByType<ChaseAI>(FindObjectsInactive.Exclude))
        {
            Health chaserHealth = oneChaser.GetComponent<Health>();
            if (chaserHealth == null || chaserHealth.team != Team.Enemy || oneChaser.GetComponent<LivingDecoration>() != null)
            {
                continue;
            }
            if (oneChaser.name.ToLower().Contains("boss") || oneChaser.GetComponent<DragonBoss>() != null)
            {
                bossSpots.Add(oneChaser.transform.position.x);
                continue;
            }
            regularEnemies.Add(oneChaser);
        }
        foreach (DragonBoss oneDragon in FindObjectsByType<DragonBoss>(FindObjectsInactive.Exclude))
        {
            bossSpots.Add(oneDragon.transform.position.x);
        }
        regularEnemies.Sort((firstEnemy, secondEnemy) => firstEnemy.transform.position.x.CompareTo(secondEnemy.transform.position.x));
        float lastKeptSpot = float.MinValue;
        foreach (ChaseAI oneEnemy in regularEnemies)
        {
            float enemySpot = oneEnemy.transform.position.x;
            bool nearBoss = false;
            foreach (float bossSpot in bossSpots)
            {
                if (Mathf.Abs(enemySpot - bossSpot) < 6f)
                {
                    nearBoss = true;
                }
            }
            if (nearBoss)
            {
                continue;
            }
            if (enemySpot - lastKeptSpot < minimumGap)
            {
                oneEnemy.gameObject.SetActive(false);
                continue;
            }
            lastKeptSpot = enemySpot;
        }
    }
}
