using UnityEngine;
using UnityEngine.SceneManagement;

// A big health meter across the top of the screen for the bosses, the mini bosses and the dragon.
// It shows the nearest one while the player is close to it (fighting it), with its name above the bar.
// It is added to every level by code, so no scene needs setting up.
public class BossHealthBar : MonoBehaviour
{
    const float ShowWithin = 11f;
    const float CheckEvery = 0.25f;

    Health shownBoss;
    Health playerHealth;
    float nextCheck;
    float shownShare = 1f;
    float lagShare = 1f;
    float fadeAmount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void HookScenes()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        SceneManager.sceneLoaded += WhenSceneLoaded;
    }

    static void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        if (FindAnyObjectByType<PlayerMovement>() == null)
        {
            return;   // the title screen and the ending have no fights
        }
        new GameObject("Boss Health Bar").AddComponent<BossHealthBar>();
    }

    static bool IsBoss(Health oneHealth)
    {
        if (oneHealth == null || oneHealth.team != Team.Enemy)
        {
            return false;
        }
        string lowName = oneHealth.name.ToLower();
        return lowName.Contains("boss") || oneHealth.GetComponent<DragonBoss>() != null;
    }

    void Update()
    {
        if (Time.time >= nextCheck)
        {
            nextCheck = Time.time + CheckEvery;
            ChooseBoss();
        }
        bool showing = shownBoss != null && !shownBoss.IsDefeated;
        fadeAmount = Mathf.MoveTowards(fadeAmount, showing ? 1f : 0f, Time.deltaTime * 3f);
        if (shownBoss != null)
        {
            float wantShare = shownBoss.IsDefeated ? 0f : Mathf.Clamp01((float)shownBoss.CurrentHealth / Mathf.Max(1, shownBoss.maxHealth));
            shownShare = Mathf.MoveTowards(shownShare, wantShare, Time.deltaTime * 2f);
            // the pale part shows the health just lost, then slowly catches up
            lagShare = wantShare > lagShare ? wantShare : Mathf.MoveTowards(lagShare, wantShare, Time.deltaTime * 0.5f);
        }
    }

    void ChooseBoss()
    {
        if (playerHealth == null)
        {
            PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
            playerHealth = playerMovement != null ? playerMovement.GetComponent<Health>() : null;
            if (playerHealth == null)
            {
                return;
            }
        }
        Vector3 playerSpot = playerHealth.BodyBounds().center;
        Health nearestBoss = null;
        float nearestGap = ShowWithin;
        foreach (Health oneHealth in FindObjectsByType<Health>())
        {
            if (!IsBoss(oneHealth) || oneHealth.IsDefeated || oneHealth.IsHeld)
            {
                continue;
            }
            float bossGap = Vector2.Distance(oneHealth.BodyBounds().center, playerSpot);
            if (bossGap < nearestGap)
            {
                nearestGap = bossGap;
                nearestBoss = oneHealth;
            }
        }
        if (nearestBoss != shownBoss && nearestBoss != null)
        {
            shownBoss = nearestBoss;
            shownShare = Mathf.Clamp01((float)shownBoss.CurrentHealth / Mathf.Max(1, shownBoss.maxHealth));
            lagShare = shownShare;
        }
        else if (nearestBoss == null && shownBoss != null && !shownBoss.IsDefeated)
        {
            shownBoss = null;
        }
    }

    static string NiceName(Health bossHealth)
    {
        if (bossHealth.GetComponent<DragonBoss>() != null)
        {
            return "The Dragon";
        }
        string bossName = bossHealth.name.Replace("BOSS", "Boss").Replace("FireImp", "Fire Imp").Replace("StoneGolem", "Stone Golem");
        return bossName.Trim();
    }

    void OnGUI()
    {
        if (fadeAmount <= 0f || shownBoss == null)
        {
            return;
        }
        float barWidth = Screen.width * 0.4f;   // narrow enough to stay clear of the HUD box
        float barHeight = Mathf.Max(12f, Screen.height * 0.024f);
        float barLeft = (Screen.width - barWidth) * 0.5f;
        // on narrow screens (like 4:3) the HUD box takes more room: start the bar past it and end it inside the safe area
        float hudRight = PlayerHud.RightEdgePixels() + Screen.width * 0.02f;
        if (barLeft < hudRight)
        {
            barLeft = hudRight;
            barWidth = Mathf.Max(Screen.width * 0.2f, Screen.width * (1f - PlayerHud.SafeEdge) - barLeft);
        }
        int nameSize = ScreenText.SizeFor(0.032f);
        float barTop = Screen.height * PlayerHud.SafeEdge + nameSize * 1.4f;   // the name sits just inside the safe area
        Color oldColor = GUI.color;

        ScreenText.Draw(new Rect(barLeft, barTop - nameSize * 1.4f, barWidth, nameSize * 1.4f), NiceName(shownBoss), nameSize, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.4f, fadeAmount), false);

        float borderSize = Mathf.Max(2f, barHeight * 0.15f);
        GUI.color = new Color(0.85f, 0.65f, 0.25f, fadeAmount);   // gold frame
        GUI.DrawTexture(new Rect(barLeft - borderSize, barTop - borderSize, barWidth + borderSize * 2f, barHeight + borderSize * 2f), Texture2D.whiteTexture);
        GUI.color = new Color(0.08f, 0.04f, 0.06f, fadeAmount);   // empty part
        GUI.DrawTexture(new Rect(barLeft, barTop, barWidth, barHeight), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 0.85f, 0.75f, 0.8f * fadeAmount);   // health just lost
        GUI.DrawTexture(new Rect(barLeft, barTop, barWidth * lagShare, barHeight), Texture2D.whiteTexture);
        GUI.color = new Color(0.8f, 0.1f, 0.12f, fadeAmount);   // health left
        GUI.DrawTexture(new Rect(barLeft, barTop, barWidth * shownShare, barHeight), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 0.45f, 0.4f, 0.6f * fadeAmount);   // a light line on top so it looks rounded
        GUI.DrawTexture(new Rect(barLeft, barTop, barWidth * shownShare, barHeight * 0.3f), Texture2D.whiteTexture);
        GUI.color = oldColor;

        int numberSize = Mathf.Max(12, Mathf.RoundToInt(barHeight * 0.8f));
        string healthText = Mathf.Max(0, shownBoss.CurrentHealth) + " / " + shownBoss.maxHealth;
        ScreenText.Draw(new Rect(barLeft, barTop, barWidth, barHeight), healthText, numberSize, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, fadeAmount), false);
    }
}
