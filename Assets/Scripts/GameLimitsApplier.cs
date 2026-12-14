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
            PlayerShield playerShield = playerObject.GetComponent<PlayerShield>();
            if (playerShield != null)
            {
                playerShield.manaCost = gameLimits.shieldManaCost;
                playerShield.holdSeconds = gameLimits.shieldSeconds;
            }
        }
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
}
