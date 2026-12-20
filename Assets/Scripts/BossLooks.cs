using UnityEngine;
using UnityEngine.SceneManagement;

// Makes every boss look completely different from its mini boss (QA and playtest: the skeletons, the fire
// imps and the stone golems each looked the same as their mini boss). Each pair shares one model, so the look
// is changed when the level loads. Every boss is also 20% bigger and has a glowing aura around it:
//   Skeleton Mini Boss    "the Bone Warden": blackened bones with a sickly green outline
//   Skeleton BOSS         "the Skeleton King": bright silver bones, gold outline, golden aura
//   FireImp Mini Boss     the imp's own colours
//   FireImp BOSS          "the Inferno Imp": dark skin with red and orange glowing lava cracks, red aura
//   StoneGolem Mini Boss  "the Moss Golem": mossy green stone
//   StoneGolem BOSS       "the Crystal Golem": blue crystal stone, blue aura
// Only the looks and size change; the fights stay the same. It works by itself (nothing is added by hand).
public static class BossLooks
{
    const float bossGrowth = 1.2f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartWatching()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        SceneManager.sceneLoaded += WhenSceneLoaded;
        DressBosses();
    }

    static void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        DressBosses();
    }

    static void DressBosses()
    {
        foreach (Health oneHealth in Object.FindObjectsByType<Health>(FindObjectsInactive.Include))
        {
            if (oneHealth.GetComponent<BossLookDone>() != null)
            {
                continue;
            }
            switch (oneHealth.name)
            {
                case "Skeleton Mini Boss":
                    Recolor(oneHealth.gameObject, new Color(0.3f, 0.33f, 0.3f), Color.clear, new Color(0.4f, 1f, 0.45f));
                    break;
                case "Skeleton BOSS":
                    Recolor(oneHealth.gameObject, new Color(0.92f, 0.93f, 0.97f), Color.clear, new Color(1f, 0.78f, 0.25f));
                    MakeBoss(oneHealth, new Color(1f, 0.85f, 0.35f));
                    break;
                case "FireImp Mini Boss":
                    break;   // keeps the imp's own colours (the look the boss used to have)
                case "FireImp BOSS":
                    // dark skin with the lava cracks burning red and orange (Resources/Bosses/FireImpBossSkin,
                    // made from the imp's own skin and glow pictures)
                    Recolor(oneHealth.gameObject, Color.white, new Color(1.2f, 0.25f, 0.04f), Color.clear);
                    SetSkin(oneHealth.gameObject, Resources.Load<Texture2D>("Bosses/FireImpBossSkin"));
                    MakeBoss(oneHealth, new Color(1f, 0.25f, 0.05f));
                    break;
                case "StoneGolem Mini Boss":
                    Recolor(oneHealth.gameObject, new Color(0.55f, 0.75f, 0.45f), Color.clear, Color.clear);
                    break;
                case "StoneGolem BOSS":
                    Recolor(oneHealth.gameObject, new Color(0.45f, 0.55f, 0.85f), new Color(0.2f, 0.7f, 1.6f), Color.clear);
                    MakeBoss(oneHealth, new Color(0.35f, 0.75f, 1f));
                    break;
                default:
                    continue;
            }
            oneHealth.gameObject.AddComponent<BossLookDone>();
        }
    }

    // 20% bigger (feet kept on the same spot) with a glowing aura behind it.
    static void MakeBoss(Health bossHealth, Color auraColor)
    {
        Transform bossTransform = bossHealth.transform;
        Physics2D.SyncTransforms();
        float feetBefore = bossHealth.BodyBounds().min.y;
        bossTransform.localScale = bossTransform.localScale * bossGrowth;
        Physics2D.SyncTransforms();
        float feetAfter = bossHealth.BodyBounds().min.y;
        bossTransform.position += new Vector3(0f, feetBefore - feetAfter, 0f);
        Physics2D.SyncTransforms();
        BossAura bossAura = bossHealth.gameObject.AddComponent<BossAura>();
        bossAura.auraColor = auraColor;
    }

    // Puts a different skin picture on every part of the model.
    static void SetSkin(GameObject bossObject, Texture2D skinPicture)
    {
        if (skinPicture == null)
        {
            return;
        }
        foreach (Renderer onePart in bossObject.GetComponentsInChildren<Renderer>(true))
        {
            if (onePart is SpriteRenderer || onePart is ParticleSystemRenderer || onePart.name.ToLower().Contains("crown"))
            {
                continue;
            }
            foreach (Material oneMaterial in onePart.materials)
            {
                if (oneMaterial.HasProperty("_BaseMap"))
                {
                    oneMaterial.SetTexture("_BaseMap", skinPicture);
                }
                if (oneMaterial.HasProperty("_MainTex"))
                {
                    oneMaterial.SetTexture("_MainTex", skinPicture);
                }
            }
        }
    }

    // Changes the body colour, the glow and the outline of every part of the model (crowns keep their own look).
    static void Recolor(GameObject bossObject, Color bodyColor, Color glowColor, Color outlineColor)
    {
        foreach (Renderer onePart in bossObject.GetComponentsInChildren<Renderer>(true))
        {
            if (onePart is SpriteRenderer || onePart is ParticleSystemRenderer || onePart.name.ToLower().Contains("crown"))
            {
                continue;
            }
            foreach (Material oneMaterial in onePart.materials)
            {
                if (oneMaterial.HasProperty("_OutlineColor"))
                {
                    if (outlineColor.a > 0f)
                    {
                        oneMaterial.SetColor("_OutlineColor", outlineColor);
                    }
                    continue;
                }
                if (oneMaterial.HasProperty("_BaseColor"))
                {
                    oneMaterial.SetColor("_BaseColor", bodyColor);
                }
                if (oneMaterial.HasProperty("_Color"))
                {
                    oneMaterial.SetColor("_Color", bodyColor);
                }
                if (glowColor.a > 0f && oneMaterial.HasProperty("_EmissionColor"))
                {
                    oneMaterial.EnableKeyword("_EMISSION");
                    oneMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    oneMaterial.SetColor("_EmissionColor", glowColor);
                }
            }
        }
    }
}

// Marks a boss whose look has been changed, so it is never changed twice.
public class BossLookDone : MonoBehaviour
{
}

// A soft glow behind a boss that pulses slowly, with sparks drifting up from it.
public class BossAura : MonoBehaviour
{
    public Color auraColor = Color.white;
    [Tooltip("Lots of red, orange and yellow flames rising off the whole body (the fire imp boss).")]
    public bool flamesRising = false;

    Health bossHealth;
    SpriteRenderer auraRenderer;
    float nextSparkTime;

    void Start()
    {
        bossHealth = GetComponent<Health>();
        GameObject auraObject = new GameObject("Boss Aura");
        auraObject.transform.SetParent(transform, false);
        auraRenderer = auraObject.AddComponent<SpriteRenderer>();
        auraRenderer.sprite = SparkEffects.DotSprite();
        // drawn on the boss's own layer, just behind it
        Renderer bodyRenderer = null;
        foreach (Renderer onePart in GetComponentsInChildren<Renderer>())
        {
            if (onePart != auraRenderer && !(onePart is ParticleSystemRenderer))
            {
                bodyRenderer = onePart;
                break;
            }
        }
        auraRenderer.sortingLayerID = bodyRenderer != null ? bodyRenderer.sortingLayerID : 0;
        auraRenderer.sortingOrder = (bodyRenderer != null ? bodyRenderer.sortingOrder : 0) - 1;
    }

    void LateUpdate()
    {
        if (auraRenderer == null || bossHealth == null)
        {
            return;
        }
        bool showAura = !bossHealth.IsDefeated && bossHealth.gameObject.activeInHierarchy;
        auraRenderer.enabled = showAura;
        if (!showAura)
        {
            return;
        }
        Bounds bodyBox = bossHealth.BodyBounds();
        Transform auraTransform = auraRenderer.transform;
        auraTransform.position = new Vector3(bodyBox.center.x, bodyBox.center.y, transform.position.z + 0.5f);
        auraTransform.rotation = Quaternion.identity;
        float auraSize = Mathf.Max(bodyBox.size.x, bodyBox.size.y) * 1.7f;
        Vector3 parentScale = transform.lossyScale;
        float spriteSize = Mathf.Max(0.001f, auraRenderer.sprite.bounds.size.x);
        auraTransform.localScale = new Vector3(
            auraSize / (spriteSize * Mathf.Max(0.0001f, Mathf.Abs(parentScale.x))),
            auraSize / (spriteSize * Mathf.Max(0.0001f, Mathf.Abs(parentScale.y))),
            1f);
        float pulseAmount = 0.35f + 0.12f * Mathf.Sin(Time.time * 2.5f);
        auraRenderer.color = new Color(auraColor.r, auraColor.g, auraColor.b, pulseAmount);
        if (Time.time >= nextSparkTime && flamesRising)
        {
            // flames licking up off the whole body: mostly red, some orange, a few yellow tips
            nextSparkTime = Time.time + Random.Range(0.02f, 0.05f);
            float colorPick = Random.value;
            Color flameColor = colorPick < 0.55f ? new Color(1f, 0.12f, 0.05f, 0.95f) : (colorPick < 0.88f ? new Color(1f, 0.45f, 0.08f, 0.95f) : new Color(1f, 0.85f, 0.3f, 0.95f));
            Vector3 flameSpot = new Vector3(Random.Range(bodyBox.min.x, bodyBox.max.x), Random.Range(bodyBox.min.y, bodyBox.max.y), 0f);
            SparkEffects.MakeSpark(flameSpot, new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(1.2f, 2.2f), 0f), flameColor, Random.Range(0.35f, 0.6f), Random.Range(0.9f, 1.6f), 0f, auraRenderer);
        }
        else if (Time.time >= nextSparkTime)
        {
            nextSparkTime = Time.time + Random.Range(0.12f, 0.3f);
            Vector3 sparkSpot = new Vector3(Random.Range(bodyBox.min.x, bodyBox.max.x), Random.Range(bodyBox.min.y, bodyBox.center.y), 0f);
            SparkEffects.MakeSpark(sparkSpot, new Vector3(Random.Range(-0.2f, 0.2f), 1f, 0f), auraColor, 0.7f, 0.6f, 0f, auraRenderer);
        }
    }
}
