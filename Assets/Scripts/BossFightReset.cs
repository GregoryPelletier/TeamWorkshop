using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Falling back from a boss fight: if the player runs back out of the boss's area (back through the gate
// before it) or simply gets far enough away from the boss, the fight is called off. If either one was
// hurt, the player and the boss both go back to full health, and the boss walks back to where it started.
// Works on every level by itself (made by code), for every creature with "Boss" in its name and the dragon.
public class BossFightReset : MonoBehaviour
{
    [Tooltip("The fight starts when the player comes this close to a boss.")]
    public float fightRange = 9f;
    [Tooltip("The fight is called off when the player gets this far from the boss.")]
    public float fallBackRange = 16f;

    static BossFightReset resetInstance;

    Health playerHealth;
    readonly List<Health> bossList = new List<Health>();
    readonly Dictionary<Health, float> fightGateX = new Dictionary<Health, float>();
    readonly HashSet<Health> bossesFighting = new HashSet<Health>();
    float nextCheckTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void MakeReset()
    {
        if (resetInstance != null)
        {
            return;
        }
        GameObject resetObject = new GameObject("Boss Fight Reset");
        DontDestroyOnLoad(resetObject);
        resetInstance = resetObject.AddComponent<BossFightReset>();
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
        FindBosses();
    }

    void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        FindBosses();
    }

    void FindBosses()
    {
        bossList.Clear();
        fightGateX.Clear();
        bossesFighting.Clear();
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        playerHealth = playerMovement != null ? playerMovement.GetComponent<Health>() : null;
        if (playerHealth == null)
        {
            return;
        }
        List<float> gateSpots = new List<float>();
        foreach (ArenaGate oneGate in FindObjectsByType<ArenaGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            gateSpots.Add(oneGate.transform.position.x);
        }
        foreach (Health oneHealth in FindObjectsByType<Health>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!IsBoss(oneHealth))
            {
                continue;
            }
            bossList.Add(oneHealth);
            // the closest gate before the boss marks the edge of its area (none = no edge, only distance counts)
            float bossX = oneHealth.transform.position.x;
            float edgeX = float.NegativeInfinity;
            foreach (float gateX in gateSpots)
            {
                if (gateX < bossX && gateX > edgeX)
                {
                    edgeX = gateX;
                }
            }
            fightGateX[oneHealth] = edgeX;
        }
    }

    static bool IsBoss(Health oneHealth)
    {
        if (oneHealth.team != Team.Enemy || oneHealth.lockedWithKey)
        {
            return false;
        }
        if (oneHealth.GetComponent<DragonBoss>() != null)
        {
            return true;
        }
        return oneHealth.name.ToLower().Contains("boss");
    }

    void Update()
    {
        if (playerHealth == null || Time.time < nextCheckTime)
        {
            return;
        }
        nextCheckTime = Time.time + 0.2f;
        Vector2 playerSpot = playerHealth.transform.position;
        foreach (Health oneBoss in bossList)
        {
            if (oneBoss == null || !oneBoss.gameObject.activeInHierarchy || oneBoss.IsDefeated || oneBoss.IsHeld)
            {
                bossesFighting.Remove(oneBoss);
                continue;
            }
            float bossGap = Vector2.Distance(playerSpot, oneBoss.transform.position);
            if (!bossesFighting.Contains(oneBoss))
            {
                if (bossGap <= fightRange)
                {
                    bossesFighting.Add(oneBoss);
                }
                continue;
            }
            bool backThroughGate = playerSpot.x < fightGateX[oneBoss] - 0.5f;
            if (backThroughGate || bossGap > fallBackRange)
            {
                bossesFighting.Remove(oneBoss);
                CallOffFight(oneBoss);
            }
        }
    }

    // The player fell back: both are healed (if anyone was hurt), and the boss goes back to its spot.
    void CallOffFight(Health oneBoss)
    {
        bool anyoneHurt = playerHealth.CurrentHealth < playerHealth.maxHealth || oneBoss.CurrentHealth < oneBoss.maxHealth;
        if (!anyoneHurt || playerHealth.IsDefeated)
        {
            return;
        }
        playerHealth.RefillHealth();
        oneBoss.RefillHealth();
        // walkers go back home; the dragon keeps flying its own way
        if (oneBoss.GetComponent<DragonBoss>() == null)
        {
            Vector3 homeSpot = oneBoss.HomePosition;
            oneBoss.transform.position = homeSpot;
            Rigidbody2D bossBody = oneBoss.GetComponent<Rigidbody2D>();
            if (bossBody != null)
            {
                bossBody.position = homeSpot;
                bossBody.linearVelocity = Vector2.zero;
            }
        }
        string bossName = oneBoss.name.Replace("BOSS", "Boss").Replace("FireImp", "Fire Imp").Replace("StoneGolem", "Stone Golem");
        GameMessage.Show("You fell back. You and the " + bossName + " are back to full health.", 3f);
    }
}
