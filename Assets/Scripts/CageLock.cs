using UnityEngine;

// Goes on a boss cage (with a Health that has Locked With Key ticked and Holding set to the boss).
// The boss stays locked inside until the player, holding the BossKey, touches the cage. Then the cage opens
// and the fight begins. Touching it without the key just shows a hint.
[RequireComponent(typeof(Health))]
public class CageLock : MonoBehaviour
{
    [Tooltip("How close the player has to be to the cage to open it (0.1 means touching it).")]
    public float openRange = 0.1f;
    public string messageWhenLocked = "The cage is locked. The key is hidden up in the trees somewhere before the boss.";
    public string messageWhenOpened = "The cage is open! The boss is free. Fight!";

    Health cageHealth;
    Health playerHealth;
    float nextHintTime;

    void Awake()
    {
        cageHealth = GetComponent<Health>();
    }

    void Update()
    {
        if (cageHealth.IsDefeated)
        {
            return;
        }
        if (playerHealth == null)
        {
            playerHealth = FindPlayer();
            if (playerHealth == null)
            {
                return;
            }
        }
        // the gap between the edge of the player and the edge of the cage (0 when they touch)
        Bounds cageBox = cageHealth.BodyBounds();
        Bounds playerBox = playerHealth.BodyBounds();
        float sideGap = Mathf.Max(0f, Mathf.Abs(playerBox.center.x - cageBox.center.x) - cageBox.extents.x - playerBox.extents.x);
        float upGap = Mathf.Max(0f, Mathf.Abs(playerBox.center.y - cageBox.center.y) - cageBox.extents.y - playerBox.extents.y);
        if (sideGap > openRange || upGap > openRange)
        {
            return;
        }
        if (!BossKey.HasKey)
        {
            if (Time.time >= nextHintTime)
            {
                nextHintTime = Time.time + 4f;
                GameMessage.Show(messageWhenLocked + " Press L for the Light Orb to help find it.", 3.5f);
            }
            return;
        }
        OpenCage();
    }

    // Opens the cage: the boss inside is let out (the cage Health's Holding) and the broken cage picture shows.
    public void OpenCage()
    {
        cageHealth.lockedWithKey = false;
        cageHealth.messageWhenDefeated = "";
        cageHealth.DefeatNow();
        GameMessage.Show(messageWhenOpened);
    }

    static Health FindPlayer()
    {
        foreach (Health oneHealth in Health.All)
        {
            if (oneHealth != null && oneHealth.team == Team.Player)
            {
                return oneHealth;
            }
        }
        return null;
    }
}
