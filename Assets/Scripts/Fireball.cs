using UnityEngine;

// Attach to the Fireball prefab (Rigidbody2D + CircleCollider2D set to Is Trigger).
public class Fireball : MonoBehaviour
{
    public float speed = 12f;
    public float damage = 10f;
    public float lifetime = 3f;   // auto-destroy so stray fireballs never pile up

    // Set by SpellUpgrade when the player earns the Fireball upgrade in the castle: bigger and stronger fireballs.
    public static float upgradeScale = 1f;

    // Called by the caster right after Instantiate.
    public void Init(Vector2 flyDirection)
    {
        var fireballBody = GetComponent<Rigidbody2D>();
        fireballBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;   // never skips through thin ground
        fireballBody.linearVelocity = flyDirection.normalized * speed;   // Unity 6. Older versions: fireballBody.velocity
        transform.localScale *= Mathf.Lerp(1f, upgradeScale, 0.6f);

        // flip the sprite if the fireball is going left
        if (flyDirection.x < 0f)
        {
            Vector3 fireballScale = transform.localScale;
            fireballScale.x = -Mathf.Abs(fireballScale.x);
            transform.localScale = fireballScale;
        }

        gameObject.AddComponent<SparkTrail>();   // embers trail behind it
        Destroy(gameObject, lifetime);
    }

    // a burst of fire sparks where it hits (whatever it hurts makes its own sound, so only the ground needs one)
    void Explode(bool withSound)
    {
        SparkEffects.Burst(transform.position, new Color(1f, 0.9f, 0.4f), new Color(1f, 0.3f, 0.05f), 16, 3.5f, 1.1f, GetComponent<SpriteRenderer>());
        if (withSound)
        {
            PlayerMana.PlaySound("SpellHit", 0.45f);
        }
    }

    void OnTriggerEnter2D(Collider2D otherCollider)
    {
        if (otherCollider.GetComponentInParent<FireballCaster>() != null)
        {
            return; // ignore the player who cast it
        }

        // Anything with Health (an enemy, a wooden gate, a cage) takes the fireball's damage as fire.
        Health hitHealth = otherCollider.GetComponentInParent<Health>();
        if (hitHealth != null)
        {
            if (hitHealth.IsDefeated || !hitHealth.CanBeHurtBy(Team.Player))
            {
                return;
            }
            // an enemy on Enemy Settings takes its own Fireball damage, anything else the normal damage on Spell Settings
            Knockback.NextHit(transform.position - (Vector3)GetComponent<Rigidbody2D>().linearVelocity.normalized, hitHealth, Knockback.FireballPush);
            if (!PlayerHits.HitListedEnemy(hitHealth, PlayerAttack.Fireball, DamageType.Fire, Team.Player, upgradeScale))
            {
                hitHealth.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(SpellSettings.Current.fireballDamage * upgradeScale)), DamageType.Fire, Team.Player);
            }
            Explode(false);
            Destroy(gameObject);   // fireball is used up on impact
            return;
        }

        if (otherCollider.isTrigger)
        {
            return;                                   // ignore pickups, zones, etc.
        }
        Explode(true);
        Destroy(gameObject);   // fireball is used up on walls and the ground
    }
}
