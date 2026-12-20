using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Catching a breath in a boss fight: if the mage backs far enough away from a boss, mini boss or the dragon
// that he stops being in combat (so his own health comes back quickly), that boss gets its health back too,
// at the same speed (the same share of its health each second). The mage's own health and healing are
// not changed at all. Works on every level by itself (made by code), for every creature with "Boss" in its
// name and the dragon.
public class BossFightReset : MonoBehaviour
{
    [Tooltip("The fight starts when the player comes this close to a boss.")]
    public float fightRange = 9f;
    [Tooltip("The boss heals only while the player is at least this far away (and out of combat, so healing quickly).")]
    public float fallBackRange = 10f;

    static BossFightReset resetInstance;

    // How far the mage can back away from a boss before it starts healing.
    public static float HealDistance
    {
        get
        {
            return resetInstance != null ? resetInstance.fallBackRange : 10f;
        }
    }

    Health playerHealth;
    readonly List<Health> bossList = new List<Health>();
    readonly Dictionary<Health, float> fightGateX = new Dictionary<Health, float>();
    readonly HashSet<Health> bossesFighting = new HashSet<Health>();
    readonly Dictionary<Health, float> healOwed = new Dictionary<Health, float>();
    readonly HashSet<Health> toldHealing = new HashSet<Health>();
    const float CheckEvery = 0.2f;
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
        healOwed.Clear();
        toldHealing.Clear();
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        playerHealth = playerMovement != null ? playerMovement.GetComponent<Health>() : null;
        if (playerHealth == null)
        {
            return;
        }
        List<float> gateSpots = new List<float>();
        foreach (ArenaGate oneGate in FindObjectsByType<ArenaGate>(FindObjectsInactive.Include))
        {
            gateSpots.Add(oneGate.transform.position.x);
        }
        foreach (Health oneHealth in FindObjectsByType<Health>(FindObjectsInactive.Include))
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
        nextCheckTime = Time.time + CheckEvery;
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
                    toldHealing.Remove(oneBoss);
                }
                continue;
            }
            bool backedOff = bossGap >= fallBackRange && !playerHealth.InCombat() && !playerHealth.IsDefeated;
            if (backedOff)
            {
                HealBoss(oneBoss);
            }
        }
    }

    // The boss gets back the same share of its health each second as the mage does out of combat.
    void HealBoss(Health oneBoss)
    {
        if (oneBoss.CurrentHealth >= oneBoss.maxHealth)
        {
            return;
        }
        float playerShare = playerHealth.healAmount > 0 && playerHealth.healDelay > 0f ? playerHealth.healAmount / playerHealth.healDelay / playerHealth.maxHealth : 1f / 3f;
        float owedNow = 0f;
        healOwed.TryGetValue(oneBoss, out owedNow);
        owedNow += playerShare * oneBoss.maxHealth * CheckEvery;
        int wholePoints = Mathf.FloorToInt(owedNow);
        if (wholePoints > 0)
        {
            oneBoss.GainHealth(wholePoints);
            owedNow -= wholePoints;
        }
        healOwed[oneBoss] = owedNow;
        if (!toldHealing.Contains(oneBoss))
        {
            toldHealing.Add(oneBoss);
            string bossName = oneBoss.name.Replace("BOSS", "Boss").Replace("FireImp", "Fire Imp").Replace("StoneGolem", "Stone Golem").Replace("Dragon Boss", "Dragon");
            GameMessage.Show("You backed off to heal, and the " + bossName + " is healing too!", 3f);
        }
    }
}
