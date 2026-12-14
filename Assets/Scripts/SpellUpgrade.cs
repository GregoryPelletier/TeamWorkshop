using UnityEngine;

// A boss from an earlier level has come back to the dragon's castle with two minions.
// When all of them (Must Defeat) are beaten, the spell the player first won from that boss gets stronger:
//   Fireball:      bigger fireballs that hit 1.6 times as hard, cast faster and cheaper
//   Thunderstorm:  a wider storm that lasts longer and hits twice as hard
//   Frost Shatter: faster shards that hit twice as hard and freeze twice as long
public class SpellUpgrade : MonoBehaviour
{
    public enum UpgradeKind { Fireball, Thunderstorm, FrostShatter }

    public UpgradeKind upgradeKind = UpgradeKind.Fireball;
    [Tooltip("The boss and its minions. The upgrade comes when every one of them is defeated.")]
    public Health[] mustDefeat = new Health[0];
    public string upgradeMessage = "";

    public bool IsDone { get; private set; }

    float nextCheckTime;

    void Awake()
    {
        // a fresh start every time the castle loads
        if (upgradeKind == UpgradeKind.Fireball)
        {
            Fireball.upgradeScale = 1f;
        }
    }

    void Update()
    {
        if (IsDone || Time.time < nextCheckTime)
        {
            return;
        }
        nextCheckTime = Time.time + 0.25f;
        if (mustDefeat.Length == 0)
        {
            return;
        }
        foreach (Health oneHealth in mustDefeat)
        {
            if (oneHealth != null && !oneHealth.IsDefeated)
            {
                return;
            }
        }
        IsDone = true;
        ApplyUpgrade();
    }

    void ApplyUpgrade()
    {
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement == null)
        {
            return;
        }
        GameObject playerObject = playerMovement.gameObject;
        if (upgradeKind == UpgradeKind.Fireball)
        {
            Fireball.upgradeScale = 1.6f;
            FireballCaster fireballCaster = playerObject.GetComponent<FireballCaster>();
            if (fireballCaster != null)
            {
                fireballCaster.cooldown *= 0.6f;   // every spell costs the same 20 mana, upgraded or not
            }
        }
        else if (upgradeKind == UpgradeKind.Thunderstorm)
        {
            RainCaster rainCaster = playerObject.GetComponent<RainCaster>();
            if (rainCaster != null)
            {
                rainCaster.duration *= 1.6f;
                rainCaster.damage += 1;
                rainCaster.lightningDamage += 1;
                rainCaster.cloudWidth *= 1.5f;
                rainCaster.lightningEvery *= 0.7f;
                rainCaster.cooldown *= 0.75f;
            }
        }
        else
        {
            FrostCaster frostCaster = playerObject.GetComponent<FrostCaster>();
            if (frostCaster != null)
            {
                frostCaster.frostDamage *= 2f;
                frostCaster.freezeSeconds *= 2f;
                frostCaster.shardSpeed *= 1.3f;
                frostCaster.cooldown *= 0.6f;
            }
        }
        string shownMessage = upgradeMessage;
        if (string.IsNullOrEmpty(shownMessage))
        {
            shownMessage = upgradeKind + " is stronger!";
        }
        GameMessage.Show(shownMessage, 5f);
    }
}
