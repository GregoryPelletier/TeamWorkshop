using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// The reward for beating a level's boss: the mage's max health goes up by 5 (and he gets those 5 points
// straight away). The bonus stays for the rest of the game: Level 2 starts at 25, Level 3 at 30, the castle at 35.
// Each level's boss counts once, so restarting a level never gives the bonus twice.
// A new game (the title screen) starts over at the normal health.
// It makes itself (nothing is added to the levels by hand).
public class BossReward : MonoBehaviour
{
    // set in Assets/Resources/Settings/Boss Settings
    static int HealthReward
    {
        get
        {
            return BossSettings.Current.healthRewardPerBoss;
        }
    }

    static BossReward rewardInstance;
    static readonly HashSet<string> levelsRewarded = new HashSet<string>();

    Health playerHealth;
    int levelStartMax;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void MakeReward()
    {
        if (rewardInstance != null)
        {
            return;
        }
        GameObject rewardObject = new GameObject("Boss Reward");
        DontDestroyOnLoad(rewardObject);
        rewardInstance = rewardObject.AddComponent<BossReward>();
    }

    // The bonus earned so far in this game.
    public static int BonusHealth
    {
        get
        {
            return levelsRewarded.Count * HealthReward;
        }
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
        SetUpLevel(SceneManager.GetActiveScene());
    }

    void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        SetUpLevel(loadedScene);
    }

    void SetUpLevel(Scene levelScene)
    {
        if (levelScene.name == "TitleScreen")
        {
            levelsRewarded.Clear();   // a new game starts from the normal health
            return;
        }
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        playerHealth = playerMovement != null ? playerMovement.GetComponent<Health>() : null;
        if (playerHealth == null)
        {
            return;
        }
        // the bonus from the bosses already beaten
        levelStartMax = PlayerSettings.Current.playerMaxHealth;
        playerHealth.maxHealth = levelStartMax + BonusHealth;
        playerHealth.RefillHealth();

        // the boss of this level (Levels 1 to 3; the castle ends with the dragon)
        if (!levelScene.name.StartsWith("Level1") && !levelScene.name.StartsWith("Level2") && !levelScene.name.StartsWith("Level3"))
        {
            return;
        }
        foreach (Health oneHealth in FindObjectsByType<Health>(FindObjectsInactive.Include))
        {
            if (oneHealth.team == Team.Enemy && oneHealth.name.EndsWith("BOSS") && oneHealth.gameObject.scene == levelScene)
            {
                string levelName = levelScene.name;
                oneHealth.WasDefeated += () => GiveReward(levelName);
            }
        }
    }

    void GiveReward(string levelName)
    {
        if (levelsRewarded.Contains(levelName) || playerHealth == null || playerHealth.IsDefeated)
        {
            return;
        }
        levelsRewarded.Add(levelName);
        playerHealth.maxHealth = levelStartMax + BonusHealth;
        playerHealth.GainHealth(HealthReward);
        GameMessage.Show("Boss defeated! Max health +" + HealthReward + " (now " + playerHealth.maxHealth + ")", 4f);
        PlayerMana.PlaySound("SpellPickup", 0.8f);
        SparkEffects.Burst(playerHealth.BodyBounds().center, new Color(1f, 0.35f, 0.4f), new Color(1f, 0.85f, 0.4f), 24, 2.5f, 1.1f, playerHealth.GetComponentInChildren<SpriteRenderer>());
    }
}
