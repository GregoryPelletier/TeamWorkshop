using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Puts the numbers from the settings files (Assets/Resources/Settings) into the level each time one loads:
// Player Settings and Spell Settings onto the mage, Enemy Settings onto every enemy, boss and living
// piece of furniture, and Hazard Settings onto the traps. It also spaces out the enemies (Enemy Behavior).
// Other numbers (mana, crystals, golden jars, boss fighting, the dragon's fire, the stone rain) are read
// straight from their files by their own scripts.
// It makes itself (nothing is added to the levels by hand).
public class SettingsApplier : MonoBehaviour
{
    static SettingsApplier applierInstance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void MakeApplier()
    {
        if (applierInstance != null)
        {
            return;
        }
        GameObject applierObject = new GameObject("Settings Applier");
        DontDestroyOnLoad(applierObject);
        applierInstance = applierObject.AddComponent<SettingsApplier>();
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
        ApplySettings();
    }

    void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        ApplySettings();
    }

    void ApplySettings()
    {
        ApplyToPlayer();
        SpaceOutEnemies(EnemyBehavior.Current.enemyMinimumGap);
        ApplyToEnemies();
        ApplyToHazards();
    }

    // Spell costs, the shield, and the normal damage of the staff and spells.
    void ApplyToPlayer()
    {
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement == null)
        {
            return;
        }
        PlayerSettings playerSettings = PlayerSettings.Current;
        SpellSettings spellSettings = SpellSettings.Current;
        GameObject playerObject = playerMovement.gameObject;
        FireballCaster fireballCaster = playerObject.GetComponent<FireballCaster>();
        if (fireballCaster != null)
        {
            fireballCaster.manaCost = spellSettings.fireballCost;
        }
        RainCaster rainCaster = playerObject.GetComponent<RainCaster>();
        if (rainCaster != null)
        {
            rainCaster.manaCost = spellSettings.thunderstormCost;
            rainCaster.damage = spellSettings.thunderstormRainDamage;
            rainCaster.lightningDamage = spellSettings.lightningBoltDamage;
        }
        FrostCaster frostCaster = playerObject.GetComponent<FrostCaster>();
        if (frostCaster != null)
        {
            frostCaster.manaCost = spellSettings.frostShatterCost;
            frostCaster.frostDamage = spellSettings.frostShatterDamage;
        }
        RootCaster rootCaster = playerObject.GetComponent<RootCaster>();
        if (rootCaster != null)
        {
            rootCaster.manaCost = spellSettings.rootCrushCost;
        }
        MeleeAttack playerStaff = playerObject.GetComponent<MeleeAttack>();
        if (playerStaff != null)
        {
            playerStaff.reach = playerSettings.staffReach;
            playerStaff.damage = spellSettings.staffDamage;
        }
        PlayerShield playerShield = playerObject.GetComponent<PlayerShield>();
        if (playerShield != null)
        {
            playerShield.manaCost = playerSettings.shieldManaCost;
            playerShield.holdSeconds = playerSettings.shieldSeconds;
            playerShield.fadeSeconds = playerSettings.shieldFadeSeconds;
            playerShield.restSeconds = playerSettings.shieldRestSeconds;
        }
    }

    // Health and the damage each enemy does to the mage, from its line on Enemy Settings.
    void ApplyToEnemies()
    {
        EnemySettings enemySettings = EnemySettings.Current;
        foreach (Health oneHealth in FindObjectsByType<Health>(FindObjectsInactive.Include))
        {
            EnemyEntry enemyEntry = enemySettings.EntryFor(oneHealth);
            if (enemyEntry == null)
            {
                continue;
            }
            oneHealth.maxHealth = enemyEntry.health;
            oneHealth.RefillHealth();
            MeleeAttack enemyMelee = oneHealth.GetComponent<MeleeAttack>();
            if (enemyMelee != null)
            {
                enemyMelee.damage = enemyEntry.hitDamageToMage;
            }
            LivingDecoration livingFurniture = oneHealth.GetComponent<LivingDecoration>();
            if (livingFurniture != null)
            {
                livingFurniture.hitDamage = enemyEntry.hitDamageToMage;
                livingFurniture.thrownDamage = enemyEntry.throwDamageToMage;
            }
            EnemyThrower enemyThrower = oneHealth.GetComponent<EnemyThrower>();
            if (enemyThrower != null)
            {
                enemyThrower.thrownDamage = enemyEntry.throwDamageToMage;
            }
        }
    }

    // The damage each trap does, from its line on Hazard Settings.
    void ApplyToHazards()
    {
        HazardSettings hazardSettings = HazardSettings.Current;
        foreach (SpikeTrap oneSpikeTrap in FindObjectsByType<SpikeTrap>(FindObjectsInactive.Include))
        {
            HazardEntry hazardEntry = hazardSettings.EntryFor(oneSpikeTrap.name);
            if (hazardEntry != null)
            {
                oneSpikeTrap.damage = hazardEntry.damageToMage;
            }
        }
        foreach (FallingRock oneFallingRock in FindObjectsByType<FallingRock>(FindObjectsInactive.Include))
        {
            HazardEntry hazardEntry = hazardSettings.EntryFor(oneFallingRock.name);
            if (hazardEntry != null)
            {
                oneFallingRock.damage = hazardEntry.damageToMage;
            }
        }
    }

    // Leaves out regular enemies that stand too close to the one before them (left to right), so the level
    // is not packed with enemies. Bosses, mini bosses, the dragon, living furniture, anything near a boss and
    // anything that drops a spell or item when beaten stay.
    void SpaceOutEnemies(float minimumGap)
    {
        if (minimumGap <= 0f)
        {
            return;
        }
        List<ChaseAI> regularEnemies = new List<ChaseAI>();
        List<float> bossSpots = new List<float>();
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
            // a creature that carries something (the plant guarding a hidden spell) is never left out
            Health enemyHealth = oneEnemy.GetComponent<Health>();
            if (enemyHealth != null && enemyHealth.dropWhenDefeated != null)
            {
                lastKeptSpot = enemySpot;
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
