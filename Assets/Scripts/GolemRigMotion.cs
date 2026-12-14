using UnityEngine;

// Moves the bones of Devon's Stone Golem model by code, since the model comes with a skeleton but no animations.
// It sits on the golem (next to Health and the Animator) and reads what the golem is doing:
//   walking   legs and arms swing, the body bobs and rocks
//   attacking both fists go up over the head, then smash down
//   hurt      the body jolts back for a moment
//   defeated  the golem tips over backward and stays down (stands back up if it is revived)
//   standing  slow breathing and a little sway
public class GolemRigMotion : MonoBehaviour
{
    [Header("Walking")]
    public float stepsPerSecond = 1.6f;
    public float legSwing = 28f;
    public float armSwing = 22f;
    public float bodyBob = 0.035f;     // part of the golem's height
    public float bodyRock = 4f;

    [Header("Attacking")]
    public float attackSeconds = 0.75f;
    public float fistsUpAngle = 150f;
    public float smashAngle = 55f;
    public float smashLean = 22f;

    [Header("Hurt and defeated")]
    public float hurtSeconds = 0.3f;
    public float hurtLean = 14f;
    const float fallSeconds = 0.45f;   // golems vanish half a second after they are beaten, so the fall is quick
    public float fallAngle = 84f;

    Transform modelRoot;
    Transform hipsBone, torsoBone;
    Transform leftArm, leftHand, rightArm, rightHand;
    Transform leftLeg, leftFoot, rightLeg, rightFoot;
    Transform[] allBones;
    Quaternion[] restRotations;
    Vector3 hipsRest;
    Quaternion modelRest;
    float modelHeight = 1f;

    Animator golemAnimator;
    Health golemHealth;
    float walkPhase;
    float walkBlend;
    float attackTimer = -1f;
    bool wasAttacking;
    float hurtTimer = -1f;
    float fallTimer = -1f;

    void Awake()
    {
        modelRoot = transform.Find("Golem Model");
        if (modelRoot == null)
        {
            enabled = false;
            return;
        }
        hipsBone = FindBone("Hips");
        torsoBone = FindBone("Torso");
        leftArm = FindBone("LeftArm");
        leftHand = FindBone("LeftHand");
        rightArm = FindBone("RightArm");
        rightHand = FindBone("RightHand");
        leftLeg = FindBone("LeftLeg");
        leftFoot = FindBone("LeftFoot");
        rightLeg = FindBone("RightLeg");
        rightFoot = FindBone("RightFoot");
        allBones = new Transform[] { hipsBone, torsoBone, leftArm, leftHand, rightArm, rightHand, leftLeg, leftFoot, rightLeg, rightFoot };
        restRotations = new Quaternion[allBones.Length];
        for (int boneIndex = 0; boneIndex < allBones.Length; boneIndex++)
        {
            if (allBones[boneIndex] != null)
            {
                restRotations[boneIndex] = allBones[boneIndex].localRotation;
            }
        }
        if (hipsBone != null)
        {
            hipsRest = hipsBone.localPosition;
        }
        modelRest = modelRoot.localRotation;
        Renderer modelRenderer = modelRoot.GetComponentInChildren<Renderer>();
        if (modelRenderer != null && hipsBone != null)
        {
            // how tall the golem is in the hips' own units, so the bob is the same on every size of golem
            Vector3 topPoint = hipsBone.parent.InverseTransformPoint(modelRenderer.bounds.max);
            Vector3 bottomPoint = hipsBone.parent.InverseTransformPoint(modelRenderer.bounds.min);
            modelHeight = Mathf.Max(0.0001f, Mathf.Abs(topPoint.y - bottomPoint.y));
        }
        golemAnimator = GetComponent<Animator>();
        golemHealth = GetComponent<Health>();
        if (golemHealth != null)
        {
            golemHealth.WasHurt += OnHurt;
            golemHealth.WasDefeated += OnDefeated;
            golemHealth.WasRevived += OnRevived;
        }
    }

    void OnDestroy()
    {
        if (golemHealth != null)
        {
            golemHealth.WasHurt -= OnHurt;
            golemHealth.WasDefeated -= OnDefeated;
            golemHealth.WasRevived -= OnRevived;
        }
    }

    Transform FindBone(string boneName)
    {
        foreach (Transform oneChild in modelRoot.GetComponentsInChildren<Transform>(true))
        {
            if (oneChild.name == boneName)
            {
                return oneChild;
            }
        }
        return null;
    }

    void OnHurt()
    {
        hurtTimer = 0f;
    }

    void OnDefeated()
    {
        fallTimer = 0f;
    }

    void OnRevived()
    {
        fallTimer = -1f;
        hurtTimer = -1f;
        attackTimer = -1f;
        modelRoot.localRotation = modelRest;
    }

    bool IsAttackingNow()
    {
        if (golemAnimator == null || golemAnimator.runtimeAnimatorController == null)
        {
            return false;
        }
        AnimatorStateInfo stateNow = golemAnimator.GetCurrentAnimatorStateInfo(0);
        if (stateNow.IsName("Attack"))
        {
            return true;
        }
        if (golemAnimator.IsInTransition(0))
        {
            return golemAnimator.GetNextAnimatorStateInfo(0).IsName("Attack");
        }
        return false;
    }

    bool IsWalkingNow()
    {
        if (golemAnimator == null || golemAnimator.runtimeAnimatorController == null)
        {
            return false;
        }
        foreach (AnimatorControllerParameter oneSetting in golemAnimator.parameters)
        {
            if (oneSetting.name == "isWalking" && oneSetting.type == AnimatorControllerParameterType.Bool)
            {
                return golemAnimator.GetBool("isWalking");
            }
        }
        return false;
    }

    // Turns a bone around the model's side to side line, through the bone's own joint.
    // A plus angle swings an arm or leg forward (toward the way the golem faces).
    void Swing(Transform someBone, int boneIndex, float forwardAngle, float sideAngle)
    {
        if (someBone == null)
        {
            return;
        }
        Quaternion restWorld = someBone.parent.rotation * restRotations[boneIndex];
        Vector3 sideAxis = Quaternion.Inverse(restWorld) * (modelRoot.rotation * Vector3.right);
        Vector3 forwardAxis = Quaternion.Inverse(restWorld) * (modelRoot.rotation * Vector3.forward);
        someBone.localRotation = restRotations[boneIndex] * Quaternion.AngleAxis(-forwardAngle, sideAxis) * Quaternion.AngleAxis(sideAngle, forwardAxis);
    }

    void LateUpdate()
    {
        if (modelRoot == null)
        {
            return;
        }
        float deltaTime = Time.deltaTime;

        // tipping over when beaten
        if (fallTimer >= 0f)
        {
            fallTimer += deltaTime;
            float fallPart = Mathf.Clamp01(fallTimer / fallSeconds);
            float fallEase = fallPart * fallPart;
            modelRoot.localRotation = modelRest * Quaternion.AngleAxis(fallAngle * fallEase, Vector3.right);
            Swing(leftArm, 2, 40f * fallPart, -30f * fallPart);
            Swing(rightArm, 4, 40f * fallPart, 30f * fallPart);
            Swing(leftHand, 3, 0f, 0f);
            Swing(rightHand, 5, 0f, 0f);
            return;
        }

        bool walkingNow = IsWalkingNow();
        walkBlend = Mathf.MoveTowards(walkBlend, walkingNow ? 1f : 0f, deltaTime * 4f);
        walkPhase += deltaTime * stepsPerSecond * Mathf.PI * 2f * Mathf.Max(0.25f, walkBlend);

        bool attackingNow = IsAttackingNow();
        if (attackingNow && !wasAttacking)
        {
            attackTimer = 0f;
        }
        wasAttacking = attackingNow;

        // walking and standing
        float stepSwing = Mathf.Sin(walkPhase);
        float breathing = Mathf.Sin(Time.time * 1.7f);
        float legAngle = stepSwing * legSwing * walkBlend;
        float armAngle = stepSwing * armSwing * walkBlend + breathing * 3f * (1f - walkBlend);
        float bodyPitch = breathing * 1.5f * (1f - walkBlend) + 6f * walkBlend;
        float bodyRoll = Mathf.Sin(walkPhase) * bodyRock * walkBlend;
        float bobHeight = Mathf.Abs(Mathf.Cos(walkPhase)) * bodyBob * modelHeight * walkBlend;
        float leftArmAngle = -armAngle;
        float rightArmAngle = armAngle;
        float handBend = 10f + 8f * walkBlend;

        // attacking: fists up over the head, then a smash down
        if (attackTimer >= 0f)
        {
            attackTimer += deltaTime;
            float attackPart = attackTimer / attackSeconds;
            float fistAngle;
            float leanAngle;
            if (attackPart < 0.45f)
            {
                float raisePart = Mathf.SmoothStep(0f, 1f, attackPart / 0.45f);
                fistAngle = Mathf.Lerp(0f, fistsUpAngle, raisePart);
                leanAngle = Mathf.Lerp(0f, -8f, raisePart);
            }
            else if (attackPart < 0.6f)
            {
                float smashPart = (attackPart - 0.45f) / 0.15f;
                fistAngle = Mathf.Lerp(fistsUpAngle, smashAngle, smashPart * smashPart);
                leanAngle = Mathf.Lerp(-8f, smashLean, smashPart);
            }
            else
            {
                float backPart = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((attackPart - 0.6f) / 0.4f));
                fistAngle = Mathf.Lerp(smashAngle, 0f, backPart);
                leanAngle = Mathf.Lerp(smashLean, 0f, backPart);
            }
            leftArmAngle = fistAngle;
            rightArmAngle = fistAngle;
            bodyPitch += leanAngle;
            handBend = 20f;
            if (attackPart >= 1f)
            {
                attackTimer = -1f;
            }
        }

        // hurt: a quick jolt backward
        if (hurtTimer >= 0f)
        {
            hurtTimer += deltaTime;
            float hurtPart = hurtTimer / hurtSeconds;
            float joltAmount = Mathf.Sin(Mathf.Clamp01(hurtPart) * Mathf.PI);
            bodyPitch -= hurtLean * joltAmount;
            leftArmAngle -= 15f * joltAmount;
            rightArmAngle -= 15f * joltAmount;
            if (hurtPart >= 1f)
            {
                hurtTimer = -1f;
            }
        }

        if (hipsBone != null)
        {
            hipsBone.localPosition = hipsRest + Vector3.up * bobHeight;
        }
        Swing(hipsBone, 0, 0f, bodyRoll);
        Swing(torsoBone, 1, bodyPitch, -bodyRoll * 0.5f);
        Swing(leftArm, 2, leftArmAngle, 0f);
        Swing(rightArm, 4, rightArmAngle, 0f);
        Swing(leftHand, 3, handBend, 0f);
        Swing(rightHand, 5, handBend, 0f);
        Swing(leftLeg, 6, legAngle, 0f);
        Swing(rightLeg, 8, -legAngle, 0f);
        Swing(leftFoot, 7, -Mathf.Max(0f, legAngle) * 0.5f, 0f);
        Swing(rightFoot, 9, -Mathf.Max(0f, -legAngle) * 0.5f, 0f);
    }
}
