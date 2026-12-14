using System.Collections.Generic;
using UnityEngine;

// Automatically spawns fantasy-styled floating damage numbers above both the player
// and enemies, accumulating rapid consecutive hits on the same target into one larger number.
public class FloatingDamageText : MonoBehaviour
{
    static FloatingDamageText instance;
    static Font cachedFantasyFont;

    readonly Dictionary<Health, int> lastKnownHealth = new Dictionary<Health, int>();
    readonly List<DamagePopup> activePopups = new List<DamagePopup>();

    const float BaseScale = 0.045f;
    const float MaxComboScaleBonus = 0.025f;
    const float PopupDuration = 0.85f;
    const float CombineWindow = 0.65f;

    class DamagePopup
    {
        public Health target;
        public int totalDamage;
        public GameObject root;
        public TextMesh mainMesh;
        public TextMesh shadowMesh;
        public float spawnTime;
        public float lastHitTime;
        public float duration;
        public Vector3 velocity;
        public Color baseColor;
        public float targetScale;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (instance != null)
        {
            return;
        }
        GameObject manager = new GameObject("Floating Damage Manager");
        DontDestroyOnLoad(manager);
        instance = manager.AddComponent<FloatingDamageText>();
    }

    static Font GetFantasyFont()
    {
        if (cachedFantasyFont != null)
        {
            return cachedFantasyFont;
        }

        // 1. Optional custom fantasy font placed at Assets/Resources/Fonts/FantasyDamageFont.ttf (or .otf)
        cachedFantasyFont = Resources.Load<Font>("Fonts/FantasyDamageFont");
        if (cachedFantasyFont != null)
        {
            return cachedFantasyFont;
        }

        // 2. Fallback to classic fantasy/serif OS fonts
        string[] fantasyCandidates =
        {
            "Palatino Linotype",
            "Palatino",
            "Book Antiqua",
            "Cinzel",
            "Papyrus",
            "Georgia",
            "Times New Roman"
        };

        HashSet<string> installed = new HashSet<string>(Font.GetOSInstalledFontNames());
        for (int i = 0; i < fantasyCandidates.Length; i++)
        {
            if (installed.Contains(fantasyCandidates[i]))
            {
                cachedFantasyFont = Font.CreateDynamicFontFromOSFont(fantasyCandidates[i], 48);
                if (cachedFantasyFont != null)
                {
                    return cachedFantasyFont;
                }
            }
        }

        cachedFantasyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return cachedFantasyFont;
    }

    void LateUpdate()
    {
        TrackHealthChanges();
        AnimatePopups();
    }

    void TrackHealthChanges()
    {
        List<Health> stale = null;
        foreach (var pair in lastKnownHealth)
        {
            if (pair.Key == null)
            {
                if (stale == null) stale = new List<Health>();
                stale.Add(pair.Key);
            }
        }
        if (stale != null)
        {
            foreach (Health deadRef in stale)
            {
                lastKnownHealth.Remove(deadRef);
            }
        }

        foreach (Health h in Health.All)
        {
            if (h == null)
            {
                continue;
            }

            int current = h.CurrentHealth;
            if (!lastKnownHealth.TryGetValue(h, out int previous))
            {
                lastKnownHealth[h] = current;
                continue;
            }

            if (current < previous)
            {
                int damageTaken = previous - current;
                AddDamagePopup(h, damageTaken);
            }

            lastKnownHealth[h] = current;
        }
    }

    void AddDamagePopup(Health target, int amount)
    {
        // Check if this target already has a recent active popup we can add onto
        for (int i = activePopups.Count - 1; i >= 0; i--)
        {
            DamagePopup existing = activePopups[i];
            if (existing.target == target && existing.root != null && (Time.time - existing.lastHitTime) <= CombineWindow)
            {
                existing.totalDamage += amount;
                existing.spawnTime = Time.time;
                existing.lastHitTime = Time.time;
                existing.velocity = new Vector3(0f, 0.85f, 0f);

                string updatedLabel = "-" + existing.totalDamage;
                existing.mainMesh.text = updatedLabel;
                if (existing.shadowMesh != null)
                {
                    existing.shadowMesh.text = updatedLabel;
                }

                // Scale up slightly as the stacked damage grows, capped so huge combos stay clean
                float bonus = Mathf.Min(MaxComboScaleBonus, (existing.totalDamage - 1) * 0.004f);
                existing.targetScale = BaseScale + bonus;
                existing.root.transform.localScale = Vector3.one * (existing.targetScale * 1.25f);
                return;
            }
        }

        Bounds bounds = target.BodyBounds();
        float baseY = bounds.max.y + 0.14f;

        Font fantasyFont = GetFantasyFont();
        string label = "-" + amount;

        // Crimson red for player damage; rich antique gold for enemy damage
        Color textColor = target.team == Team.Player
            ? new Color(0.95f, 0.2f, 0.2f, 1f)
            : new Color(1f, 0.82f, 0.25f, 1f);

        GameObject popupObj = new GameObject("DamagePopup");
        popupObj.transform.position = new Vector3(bounds.center.x, baseY, -1f);
        popupObj.transform.localScale = Vector3.one * BaseScale;

        SpriteRenderer targetSprite = target.GetComponentInChildren<SpriteRenderer>();
        int sortingLayer = targetSprite != null ? targetSprite.sortingLayerID : 0;
        int sortingOrder = targetSprite != null ? targetSprite.sortingOrder + 20 : 50;

        TextMesh mainMesh = ConfigureTextMesh(popupObj, label, fantasyFont, textColor, sortingLayer, sortingOrder);

        // Dark ink drop-shadow behind the text
        GameObject shadowObj = new GameObject("Shadow");
        shadowObj.transform.SetParent(popupObj.transform, false);
        shadowObj.transform.localPosition = new Vector3(0.35f, -0.35f, 0.05f);
        TextMesh shadowMesh = ConfigureTextMesh(
            shadowObj,
            label,
            fantasyFont,
            new Color(0.08f, 0.04f, 0.02f, 0.9f),
            sortingLayer,
            sortingOrder - 1
        );

        activePopups.Add(new DamagePopup
        {
            target = target,
            totalDamage = amount,
            root = popupObj,
            mainMesh = mainMesh,
            shadowMesh = shadowMesh,
            spawnTime = Time.time,
            lastHitTime = Time.time,
            duration = PopupDuration,
            velocity = new Vector3(0f, 0.85f, 0f),
            baseColor = textColor,
            targetScale = BaseScale
        });
    }

    static TextMesh ConfigureTextMesh(
        GameObject host,
        string text,
        Font font,
        Color color,
        int sortingLayer,
        int sortingOrder)
    {
        TextMesh mesh = host.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.font = font;
        mesh.fontSize = 48;
        mesh.characterSize = 1f;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.fontStyle = FontStyle.Bold;
        mesh.color = color;

        MeshRenderer renderer = host.GetComponent<MeshRenderer>();
        if (font != null && font.material != null)
        {
            renderer.sharedMaterial = font.material;
        }
        renderer.sortingLayerID = sortingLayer;
        renderer.sortingOrder = sortingOrder;
        return mesh;
    }

    void AnimatePopups()
    {
        for (int i = activePopups.Count - 1; i >= 0; i--)
        {
            DamagePopup popup = activePopups[i];
            if (popup.root == null)
            {
                activePopups.RemoveAt(i);
                continue;
            }

            float elapsed = Time.time - popup.spawnTime;
            float t = elapsed / popup.duration;

            if (t >= 1f)
            {
                Destroy(popup.root);
                activePopups.RemoveAt(i);
                continue;
            }

            popup.root.transform.position += popup.velocity * Time.deltaTime;
            popup.velocity.y = Mathf.Lerp(0.85f, 0.2f, t);

            // Settle punch-scale smoothly back to targetScale
            float currentScale = popup.root.transform.localScale.x;
            float nextScale = Mathf.Lerp(currentScale, popup.targetScale, Time.deltaTime * 14f);
            popup.root.transform.localScale = Vector3.one * nextScale;

            float alpha = t < 0.55f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.55f) / 0.45f);

            Color c = popup.baseColor;
            c.a = alpha;
            popup.mainMesh.color = c;

            if (popup.shadowMesh != null)
            {
                Color sc = popup.shadowMesh.color;
                sc.a = alpha * 0.9f;
                popup.shadowMesh.color = sc;
            }
        }
    }
}