using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The player's information in one framed box in the top left corner, on every level:
// the mage's portrait, the health bar, the mana bar, the spells (the selected one lit up, locked ones
// greyed out with a lock) and the Esc menu hint. The frame is a lighter, slimmer version of the
// New Game button. It is made by code when a level with a player loads, so no level needs setting up.
// The pictures are in Assets/Resources/HUD.
// A Canvas Scaler keeps it the same size compared to the screen on any monitor or TV, in a window or fullscreen.
public class PlayerHud : MonoBehaviour
{
    // True while the box is on screen, so the old separate health text, spell list and Esc hint stay hidden.
    public static bool IsShowing { get; private set; }

    [Tooltip("How big the box is (1 = 600 by 253 on a 1920 by 1080 screen).")]
    public float boxScale = 0.8f;
    public Color healthColor = new Color(0.86f, 0.16f, 0.2f);
    public Color lowHealthColor = new Color(1f, 0.35f, 0.1f);
    public Color manaColor = new Color(0.22f, 0.5f, 1f);

    static PlayerHud hudInstance;

    // the box is laid out on a 600 by 253 picture; the inside of the frame starts at 46, 42
    const float BoxWidth = 600f;
    const float BoxHeight = 253f;
    // share of the screen kept clear on every side (TV safe area: everything important sits in the inner 90%)
    public const float SafeEdge = 0.05f;

    // The right edge of the HUD box on the screen, in pixels (0 when it is not showing), so other things can stay clear of it.
    public static float RightEdgePixels()
    {
        if (hudInstance == null || !IsShowing || hudInstance.hudBox == null)
        {
            return 0f;
        }
        Vector3[] boxCorners = new Vector3[4];
        hudInstance.hudBox.GetWorldCorners(boxCorners);
        return boxCorners[2].x;
    }

    Health playerHealth;
    SpellTracker playerSpells;
    PlayerMana manaSource;

    Canvas hudCanvas;
    RectTransform hudBox;
    Image healthFill;
    Image healthTrail;
    Image manaFill;
    TextMeshProUGUI healthText;
    TextMeshProUGUI manaText;
    Image manaTrail;
    RectTransform manaBarBack;
    TextMeshProUGUI healthChangeText;
    TextMeshProUGUI manaChangeText;
    float manaTrailShare = 1f;
    int lastHealth = -1;
    float healthChange;
    float healthChangeTime = -100f;
    RectTransform heartIcon;
    Image shieldIcon;
    TextMeshProUGUI shieldText;
    PlayerShield playerShield;
    Image orbIcon;
    TextMeshProUGUI orbText;
    LightOrb playerOrb;
    Image portraitPicture;
    readonly List<SpellSlot> spellSlots = new List<SpellSlot>();
    float trailShare = 1f;

    class SpellSlot
    {
        public GameObject slotObject;
        public Image slotBack;
        public TextMeshProUGUI slotText;
        public Image lockIcon;
        public Image costIcon;
        public TextMeshProUGUI costText;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void MakeHud()
    {
        if (hudInstance != null)
        {
            return;
        }
        GameObject hudObject = new GameObject("Player HUD");
        DontDestroyOnLoad(hudObject);
        hudInstance = hudObject.AddComponent<PlayerHud>();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += WhenSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        IsShowing = false;
    }

    void Start()
    {
        FindPlayer();
    }

    void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        FindPlayer();
    }

    void FindPlayer()
    {
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement == null)
        {
            // the title screen and other places without a player: no box
            playerHealth = null;
            if (hudCanvas != null)
            {
                hudCanvas.enabled = false;
            }
            IsShowing = false;
            return;
        }
        playerHealth = playerMovement.GetComponent<Health>();
        playerSpells = playerMovement.GetComponent<SpellTracker>();
        playerShield = playerMovement.GetComponent<PlayerShield>();
        manaSource = PlayerMana.For(playerMovement.gameObject);
        if (hudCanvas == null)
        {
            BuildBox();
        }
        BuildSpellSlots();
        trailShare = 1f;
        manaTrailShare = 1f;
        lastHealth = -1;
        hudCanvas.enabled = true;
        IsShowing = true;
    }

    // ---------- building the box ----------

    void BuildBox()
    {
        hudCanvas = gameObject.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 50;   // above the game, below the loading screen (999)
        CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        canvasScaler.matchWidthOrHeight = 0.5f;

        GameObject boxObject = new GameObject("HUD Box", typeof(RectTransform));
        hudBox = boxObject.GetComponent<RectTransform>();
        hudBox.SetParent(transform, false);
        // pinned inside the screen's safe area (the inner 90%), so it shows fully on any monitor or TV
        hudBox.anchorMin = new Vector2(SafeEdge, 1f - SafeEdge);
        hudBox.anchorMax = new Vector2(SafeEdge, 1f - SafeEdge);
        hudBox.pivot = new Vector2(0f, 1f);
        hudBox.sizeDelta = new Vector2(BoxWidth, BoxHeight);
        hudBox.anchoredPosition = Vector2.zero;
        hudBox.localScale = Vector3.one * boxScale;
        Image frameImage = boxObject.AddComponent<Image>();
        frameImage.sprite = LoadPicture("HudFrame");
        frameImage.raycastTarget = false;

        // the mage's portrait in a gold ring: a round window with a purple glow and the mage's face in it
        Image roundShape = MakeImage(hudBox, "Portrait", "HudCircle", 64f, 52f, 128f, 128f);
        Mask roundMask = roundShape.gameObject.AddComponent<Mask>();
        roundMask.showMaskGraphic = false;
        MakeImage(roundShape.rectTransform, "Portrait Glow", "HudPortraitBack", 0f, 0f, 128f, 128f);
        portraitPicture = MakeImage(roundShape.rectTransform, "Mage Face", "MagePortrait", 0f, 0f, 128f, 128f);
        portraitPicture.preserveAspect = true;
        MakeImage(hudBox, "Portrait Ring", "HudPortraitRing", 56f, 44f, 144f, 144f);
        TextMeshProUGUI escText = MakeText(hudBox, "Esc Hint", "<color=#FFD36A>Esc</color>  Menu", 52f, 186f, 152f, 24f, 16f, TextAlignmentOptions.Center);
        escText.color = new Color(1f, 1f, 1f, 0.85f);

        // the mana shield and the Light Orb under the portrait: their keys and what they cost
        shieldIcon = MakeImage(hudBox, "Shield Icon", "HudShield", 50f, 207f, 24f, 24f);
        shieldText = MakeText(hudBox, "Shield Hint", "", 75f, 206f, 72f, 26f, 14f, TextAlignmentOptions.Left);
        orbIcon = MakeImage(hudBox, "Orb Icon", "HudLightOrb", 144f, 207f, 24f, 24f);
        orbText = MakeText(hudBox, "Orb Hint", "", 169f, 206f, 46f, 26f, 14f, TextAlignmentOptions.Left);

        // health: a heart, the bar and the numbers
        heartIcon = MakeImage(hudBox, "Heart", "HudHeart", 216f, 52f, 30f, 30f).rectTransform;
        MakeImage(hudBox, "Health Bar", "HudBarBack", 252f, 56f, 290f, 22f);
        healthTrail = MakeImage(hudBox, "Health Lost", "HudBarFill", 255f, 59f, 284f, 16f);
        MakeFilled(healthTrail);
        healthTrail.color = new Color(1f, 0.85f, 0.55f, 0.9f);
        healthFill = MakeImage(hudBox, "Health Fill", "HudBarFill", 255f, 59f, 284f, 16f);
        MakeFilled(healthFill);
        healthFill.color = healthColor;
        healthText = MakeText(hudBox, "Health Number", "", 252f, 54f, 290f, 26f, 17f, TextAlignmentOptions.Center);

        // mana: a crystal, the bar and the numbers
        MakeImage(hudBox, "Mana Crystal", "HudMana", 216f, 86f, 30f, 30f);
        manaBarBack = MakeImage(hudBox, "Mana Bar", "HudBarBack", 252f, 90f, 290f, 22f).rectTransform;
        manaTrail = MakeImage(manaBarBack, "Mana Spent", "HudBarFill", 3f, 3f, 284f, 16f);
        MakeFilled(manaTrail);
        manaTrail.color = new Color(0.75f, 0.9f, 1f, 0.9f);
        manaFill = MakeImage(manaBarBack, "Mana Fill", "HudBarFill", 3f, 3f, 284f, 16f);
        MakeFilled(manaFill);
        manaFill.color = manaColor;
        manaText = MakeText(manaBarBack, "Mana Number", "", 0f, -2f, 290f, 26f, 17f, TextAlignmentOptions.Center);

        // the last change (like -15 or +25) pops up at the end of each bar and fades
        healthChangeText = MakeText(hudBox, "Health Change", "", 466f, 54f, 70f, 26f, 16f, TextAlignmentOptions.Right);
        manaChangeText = MakeText(hudBox, "Mana Change", "", 466f, 88f, 70f, 26f, 16f, TextAlignmentOptions.Right);
    }

    // One slot for each spell this level has (secret spells only once they are found), two to a row.
    void BuildSpellSlots()
    {
        foreach (SpellSlot oldSlot in spellSlots)
        {
            Destroy(oldSlot.slotObject);
        }
        spellSlots.Clear();
        if (playerSpells == null)
        {
            return;
        }
        for (int slotNumber = 0; slotNumber < playerSpells.SpellCount; slotNumber++)
        {
            SpellSlot newSlot = new SpellSlot();
            newSlot.slotBack = MakeImage(hudBox, "Spell " + (slotNumber + 1), "HudSpellSlot", 0f, 0f, 326f, 23f);
            newSlot.slotBack.type = Image.Type.Sliced;
            newSlot.slotBack.pixelsPerUnitMultiplier = 2.5f;
            newSlot.slotObject = newSlot.slotBack.gameObject;
            RectTransform slotTransform = newSlot.slotBack.rectTransform;
            newSlot.slotText = MakeText(slotTransform, "Name", "", 9f, 0f, 185f, 23f, 14f, TextAlignmentOptions.Left);
            // what the spell costs, spelled out ("20 mana") so it reads clearly
            newSlot.costIcon = MakeImage(slotTransform, "Cost Crystal", "HudMana", 196f, 4f, 15f, 15f);
            newSlot.costText = MakeText(slotTransform, "Cost", "", 213f, 0f, 86f, 23f, 13f, TextAlignmentOptions.Left);
            newSlot.lockIcon = MakeImage(slotTransform, "Lock", "HudLock", 302f, 4f, 15f, 15f);
            spellSlots.Add(newSlot);
        }
    }

    Image MakeImage(RectTransform parentBox, string objectName, string pictureName, float leftX, float topY, float boxWidth, float boxHeight)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform));
        RectTransform imageTransform = imageObject.GetComponent<RectTransform>();
        imageTransform.SetParent(parentBox, false);
        PlaceInBox(imageTransform, leftX, topY, boxWidth, boxHeight);
        Image newImage = imageObject.AddComponent<Image>();
        newImage.sprite = LoadPicture(pictureName);
        newImage.raycastTarget = false;
        return newImage;
    }

    TextMeshProUGUI MakeText(RectTransform parentBox, string objectName, string shownText, float leftX, float topY, float boxWidth, float boxHeight, float fontSize, TextAlignmentOptions textAlignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform));
        RectTransform textTransform = textObject.GetComponent<RectTransform>();
        textTransform.SetParent(parentBox, false);
        PlaceInBox(textTransform, leftX, topY, boxWidth, boxHeight);
        TextMeshProUGUI newText = textObject.AddComponent<TextMeshProUGUI>();
        newText.text = shownText;
        newText.fontSize = fontSize;
        newText.fontStyle = FontStyles.Bold;
        newText.alignment = textAlignment;
        newText.textWrappingMode = TextWrappingModes.NoWrap;
        newText.overflowMode = TextOverflowModes.Truncate;
        newText.raycastTarget = false;
        newText.color = Color.white;
        newText.outlineWidth = 0.22f;
        newText.outlineColor = new Color32(0, 0, 0, 255);
        return newText;
    }

    static void PlaceInBox(RectTransform itemTransform, float leftX, float topY, float boxWidth, float boxHeight)
    {
        itemTransform.anchorMin = new Vector2(0f, 1f);
        itemTransform.anchorMax = new Vector2(0f, 1f);
        itemTransform.pivot = new Vector2(0f, 1f);
        itemTransform.anchoredPosition = new Vector2(leftX, -topY);
        itemTransform.sizeDelta = new Vector2(boxWidth, boxHeight);
    }

    static void MakeFilled(Image barImage)
    {
        barImage.type = Image.Type.Filled;
        barImage.fillMethod = Image.FillMethod.Horizontal;
        barImage.fillOrigin = (int)Image.OriginHorizontal.Left;
    }

    static Sprite LoadPicture(string pictureName)
    {
        return Resources.Load<Sprite>("HUD/" + pictureName);
    }

    // ---------- keeping it up to date ----------

    void Update()
    {
        if (hudCanvas == null || !hudCanvas.enabled)
        {
            return;
        }
        if (playerHealth == null)
        {
            FindPlayer();
            return;
        }
        ShowHealth();
        ShowMana();
        ShowShield();
        ShowOrb();
        ShowSpells();
    }

    // The shield row: its key and cost, red while there is not enough mana, bright while it is up.
    void ShowShield()
    {
        if (shieldText == null)
        {
            return;
        }
        bool hasShield = playerShield != null;
        shieldIcon.enabled = hasShield;
        if (!hasShield)
        {
            shieldText.text = "";
            return;
        }
        int shieldCost = Mathf.RoundToInt(playerShield.manaCost);
        shieldText.text = "<color=#FFD36A>Shift</color> " + shieldCost;
        bool canAfford = manaSource == null || manaSource.Mana >= playerShield.manaCost;
        bool shieldOn = playerShield.IsUp || playerShield.IsFading;
        if (shieldOn)
        {
            shieldText.color = new Color(0.7f, 0.95f, 1f);
            float pulseSize = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 8f);
            shieldIcon.rectTransform.localScale = Vector3.one * pulseSize;
        }
        else
        {
            shieldText.color = canAfford ? new Color(0.7f, 0.85f, 1f) : new Color(1f, 0.4f, 0.4f);
            shieldIcon.rectTransform.localScale = Vector3.one;
        }
        shieldIcon.color = canAfford || shieldOn ? Color.white : new Color(1f, 1f, 1f, 0.5f);
    }

    // The Light Orb's key and cost, the same way as the shield.
    void ShowOrb()
    {
        if (orbText == null)
        {
            return;
        }
        if (playerOrb == null && manaSource != null)
        {
            playerOrb = manaSource.GetComponent<LightOrb>();
            if (playerOrb == null)
            {
                // every level's mage gets the Light Orb, however the level was reached (new game, next level, Go To)
                playerOrb = manaSource.gameObject.AddComponent<LightOrb>();
            }
        }
        bool hasOrb = playerOrb != null;
        orbIcon.enabled = hasOrb;
        if (!hasOrb)
        {
            orbText.text = "";
            return;
        }
        orbText.text = "<color=#FFD36A>L</color> " + Mathf.RoundToInt(playerOrb.manaCost);
        bool canAfford = manaSource == null || manaSource.Mana >= playerOrb.manaCost;
        if (playerOrb.IsLit)
        {
            orbText.color = new Color(0.7f, 0.95f, 1f);
            float pulseSize = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 8f);
            orbIcon.rectTransform.localScale = Vector3.one * pulseSize;
        }
        else
        {
            orbText.color = canAfford ? new Color(0.7f, 0.85f, 1f) : new Color(1f, 0.4f, 0.4f);
            orbIcon.rectTransform.localScale = Vector3.one;
        }
        orbIcon.color = canAfford || playerOrb.IsLit ? Color.white : new Color(1f, 1f, 1f, 0.5f);
    }

    void ShowHealth()
    {
        float healthShare = playerHealth.HealthShare();
        healthFill.fillAmount = healthShare;
        bool healthLow = healthShare <= 0.34f;
        healthFill.color = healthLow ? lowHealthColor : healthColor;
        // the lost part stays lit for a moment, then shrinks down to the new health
        if (healthShare >= trailShare)
        {
            trailShare = healthShare;
        }
        else
        {
            trailShare = Mathf.MoveTowards(trailShare, healthShare, Time.unscaledDeltaTime * 0.6f);
        }
        healthTrail.fillAmount = trailShare;
        healthText.text = playerHealth.CurrentHealth + " / " + playerHealth.maxHealth;
        if (lastHealth >= 0 && playerHealth.CurrentHealth != lastHealth)
        {
            float changeNow = playerHealth.CurrentHealth - lastHealth;
            bool sameWay = Mathf.Sign(changeNow) == Mathf.Sign(healthChange);
            healthChange = (Time.unscaledTime - healthChangeTime < 0.6f && sameWay) ? healthChange + changeNow : changeNow;
            healthChangeTime = Time.unscaledTime;
        }
        lastHealth = playerHealth.CurrentHealth;
        ShowChange(healthChangeText, healthChange, healthChangeTime, new Color(1f, 0.45f, 0.45f), new Color(0.5f, 1f, 0.5f));
        // the heart beats when health is low
        float heartSize = 1f;
        if (healthLow && !playerHealth.IsDefeated)
        {
            heartSize = 1f + 0.12f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
        }
        heartIcon.localScale = Vector3.one * heartSize;
    }

    void ShowMana()
    {
        if (manaSource == null || manaSource.maxMana <= 0f)
        {
            manaFill.fillAmount = 1f;
            manaText.text = "";
            return;
        }
        float manaShare = manaSource.Mana / manaSource.maxMana;
        manaFill.fillAmount = manaShare;
        // the spent part stays lit for a moment, then shrinks down
        if (manaShare >= manaTrailShare)
        {
            manaTrailShare = manaShare;
        }
        else if (Time.time - manaSource.LastChangeTime > 0.35f)
        {
            manaTrailShare = Mathf.MoveTowards(manaTrailShare, manaShare, Time.unscaledDeltaTime * 0.8f);
        }
        manaTrail.fillAmount = manaTrailShare;
        manaText.text = Mathf.FloorToInt(manaSource.Mana) + " / " + Mathf.RoundToInt(manaSource.maxMana);
        // a gain makes the bar glow brighter for a moment
        Color barColor = manaColor;
        float sinceChange = Time.time - manaSource.LastChangeTime;
        if (manaSource.LastChange > 0f && sinceChange < 0.5f)
        {
            barColor = Color.Lerp(new Color(0.75f, 0.95f, 1f), manaColor, sinceChange / 0.5f);
        }
        // not enough mana: the bar flashes red and shakes
        float sinceShort = Time.time - manaSource.LastShortTime;
        Vector2 barSpot = new Vector2(252f, -90f);
        if (sinceShort < 0.45f)
        {
            bool flashOn = Mathf.FloorToInt(sinceShort * 12f) % 2 == 0;
            barColor = flashOn ? new Color(1f, 0.2f, 0.25f) : barColor;
            barSpot.x += Mathf.Sin(sinceShort * 70f) * 4f * (1f - sinceShort / 0.45f);
        }
        manaBarBack.anchoredPosition = barSpot;
        manaFill.color = barColor;
        ShowChange(manaChangeText, manaSource.LastChange, manaSource.LastChangeTime, new Color(0.6f, 0.8f, 1f), new Color(0.6f, 1f, 1f), Time.time);
    }

    // The last change as a number at the end of a bar (like -15 or +25), rising and fading out.
    void ShowChange(TextMeshProUGUI changeText, float changeAmount, float changeTime, Color lossColor, Color gainColor)
    {
        ShowChange(changeText, changeAmount, changeTime, lossColor, gainColor, Time.unscaledTime);
    }

    void ShowChange(TextMeshProUGUI changeText, float changeAmount, float changeTime, Color lossColor, Color gainColor, float timeNow)
    {
        float sinceChange = timeNow - changeTime;
        if (sinceChange > 1.2f || Mathf.RoundToInt(changeAmount) == 0)
        {
            changeText.text = "";
            return;
        }
        int shownAmount = Mathf.RoundToInt(changeAmount);
        changeText.text = shownAmount > 0 ? "+" + shownAmount : shownAmount.ToString();
        Color textColor = shownAmount > 0 ? gainColor : lossColor;
        textColor.a = Mathf.Clamp01(1f - (sinceChange - 0.7f) / 0.5f);
        changeText.color = textColor;
        RectTransform changeTransform = changeText.rectTransform;
        Vector2 changeSpot = changeTransform.anchoredPosition;
        changeSpot.y = (changeText == healthChangeText ? -54f : -88f) + sinceChange * 6f;
        changeTransform.anchoredPosition = changeSpot;
    }

    void ShowSpells()
    {
        if (playerSpells == null)
        {
            return;
        }
        int shownCount = 0;
        for (int slotNumber = 0; slotNumber < spellSlots.Count; slotNumber++)
        {
            SpellSlot oneSlot = spellSlots[slotNumber];
            bool slotShown = !playerSpells.IsSecretHidden(slotNumber);
            oneSlot.slotObject.SetActive(slotShown);
            if (!slotShown)
            {
                continue;
            }
            // one under the other, below the bars
            PlaceInBox(oneSlot.slotBack.rectTransform, 216f, 122f + shownCount * 26f, 326f, 23f);
            shownCount++;

            bool slotUnlocked = playerSpells.IsSpellUnlocked(slotNumber);
            bool slotSelected = slotUnlocked && playerSpells.SelectedSlot == slotNumber;
            oneSlot.slotBack.sprite = LoadPicture(slotSelected ? "HudSpellSlotSelected" : "HudSpellSlot");
            oneSlot.lockIcon.enabled = !slotUnlocked;
            // the cost, in red while there is not enough mana for it
            float spellCost = manaSource != null ? manaSource.CostOf(playerSpells.GetSpellName(slotNumber)) : 0f;
            oneSlot.costText.text = spellCost > 0f ? Mathf.RoundToInt(spellCost) + " mana" : "";
            oneSlot.costIcon.enabled = spellCost > 0f;
            bool canAfford = manaSource == null || manaSource.Mana >= spellCost;
            oneSlot.costText.color = canAfford ? new Color(0.7f, 0.85f, 1f) : new Color(1f, 0.4f, 0.4f);
            string keyNumber = "<color=#FFD36A>" + (slotNumber + 1) + "</color>  ";
            oneSlot.slotText.text = keyNumber + playerSpells.GetSpellName(slotNumber);
            if (slotSelected)
            {
                oneSlot.slotText.color = new Color(1f, 0.95f, 0.75f);
                float pulseSize = 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 5f);
                oneSlot.slotBack.rectTransform.localScale = Vector3.one * pulseSize;
            }
            else
            {
                oneSlot.slotText.color = slotUnlocked ? Color.white : new Color(0.6f, 0.6f, 0.65f);
                oneSlot.slotBack.rectTransform.localScale = Vector3.one;
            }
            oneSlot.slotBack.color = slotUnlocked ? Color.white : new Color(1f, 1f, 1f, 0.7f);
            if (slotSelected)
            {
                // a gentler pulse in one long row, so it does not bump into the rows next to it
                oneSlot.slotBack.rectTransform.localScale = new Vector3(1f + 0.012f * Mathf.Sin(Time.unscaledTime * 5f), 1f, 1f);
            }
        }
    }
}
