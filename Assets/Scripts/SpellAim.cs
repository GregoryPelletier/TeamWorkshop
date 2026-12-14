using UnityEngine;

// How high the mage's shots fly. Every shot leaves the wand tip and then levels out at this height:
//   standing:  high enough to pass over the tiny creatures (wisps, rats), low enough to hit everything
//              else (skeletons, wolves, plants, imps, demons and the bosses).
//   crouching: just above the ground, so ducking hits the tiny ones too.
public static class SpellAim
{
    // Heights above the mage's feet.
    public static float standingHeight = 0.38f;
    public static float crouchingHeight = 0.16f;

    public static float ShotHeight(GameObject casterObject)
    {
        Health casterHealth = casterObject.GetComponent<Health>();
        float feetY = casterHealth != null ? casterHealth.BodyBounds().min.y : casterObject.transform.position.y;
        PlayerMovement playerMove = casterObject.GetComponent<PlayerMovement>();
        bool isCrouching = playerMove != null && playerMove.IsCrouching;
        return feetY + (isCrouching ? crouchingHeight : standingHeight);
    }

    // Makes a flying spell start at the wand and settle to the shot height a moment later.
    public static void SettleAt(GameObject spellObject, float flyHeight)
    {
        GlideToHeight glideScript = spellObject.AddComponent<GlideToHeight>();
        glideScript.flyHeight = flyHeight;
    }
}

// Moves a flying spell up or down to its shot height over its first few steps, then flies level.
public class GlideToHeight : MonoBehaviour
{
    public float flyHeight;
    Rigidbody2D spellBody;

    void Start()
    {
        spellBody = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        float heightGap = flyHeight - transform.position.y;
        if (Mathf.Abs(heightGap) < 0.01f)
        {
            SetClimb(0f);
            Vector3 levelSpot = transform.position;
            levelSpot.y = flyHeight;
            transform.position = levelSpot;
            Destroy(this);
            return;
        }
        // about a tenth of a second to settle
        SetClimb(Mathf.Clamp(heightGap * 12f, -4f, 4f));
    }

    void SetClimb(float climbSpeed)
    {
        if (spellBody != null && spellBody.bodyType == RigidbodyType2D.Dynamic)
        {
            Vector2 flyVelocity = spellBody.linearVelocity;
            flyVelocity.y = climbSpeed;
            spellBody.linearVelocity = flyVelocity;
        }
        else
        {
            transform.position += new Vector3(0f, climbSpeed * Time.fixedDeltaTime, 0f);
        }
    }
}
