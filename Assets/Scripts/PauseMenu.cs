using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// The pause menu. Press Esc (or P) in any level to open it.
//   Resume        goes back to the game.
//   Unstuck       moves the player back to the last safe spot they stood on.
// Secret: Ctrl+Alt+Shift+Esc (or Ctrl+Alt+Shift+Q) opens the Manager menu (spell switches, Invincible, Defeat Passed Enemies).
//   Restart Level starts the level again.
//   Quit Game     closes the game (stops Play mode in the editor).
// Cheat: Ctrl+Alt+X defeats every enemy the player has already passed (to the left of the player).
// It puts itself into every scene that has a player, so nothing has to be added to the levels.
public class PauseMenu : MonoBehaviour
{
    [Tooltip("How often (seconds) the player's position is saved as a safe spot.")]
    public float saveEvery = 0.3f;
    [Tooltip("Unstuck skips safe spots closer than this to where the player is now.")]
    public float unstuckDistance = 1.5f;
    [Tooltip("Set to false before your final build to turn off the secret Manager menu (Ctrl+Alt+Shift+Esc).")]
    public bool showSpellDebug = true;

    static PauseMenu menuInstance;

    Health playerHealth;
    Rigidbody2D playerBody;
    Collider2D playerCollider;
    SpellTracker playerSpells;
    bool isPaused;
    bool managerOpen;
    bool managerFromPause;   // was the pause menu already open when the Manager menu came up
    float nextSaveTime;
    Vector3 levelStart;
    readonly List<Vector3> safeSpots = new List<Vector3>();
    readonly List<Behaviour> pausedScripts = new List<Behaviour>();
    int resumeFrame;
    string shownNote = "";
    float noteUntil;

    static readonly string[] QuickCastKeys = { "B", "N", "M", "," };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void MakeMenu()
    {
        if (menuInstance != null)
        {
            return;
        }
        GameObject menuObject = new GameObject("Pause Menu");
        DontDestroyOnLoad(menuObject);
        menuInstance = menuObject.AddComponent<PauseMenu>();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += WhenSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
    }

    void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        SetPaused(false);
        playerHealth = null;
        playerSpells = null;
        safeSpots.Clear();
    }

    bool FindPlayer()
    {
        if (playerHealth != null)
        {
            return true;
        }
        foreach (Health oneHealth in Health.All)
        {
            if (oneHealth != null && oneHealth.team == Team.Player)
            {
                playerHealth = oneHealth;
            }
        }
        if (playerHealth == null)
        {
            return false;
        }
        playerBody = playerHealth.GetComponent<Rigidbody2D>();
        playerCollider = playerHealth.GetComponent<Collider2D>();
        playerSpells = playerHealth.GetComponent<SpellTracker>();
        levelStart = playerHealth.transform.position;
        safeSpots.Clear();
        safeSpots.Add(levelStart);
        return true;
    }

    void Update()
    {
        if (!FindPlayer())
        {
            return;
        }
        Keyboard keyboardInput = Keyboard.current;
        bool menuPressed = keyboardInput != null && (keyboardInput.escapeKey.wasPressedThisFrame || keyboardInput.pKey.wasPressedThisFrame);
        // Windows can keep Esc for itself while Alt is held, so Q works the same way (Backspace is taken by Unity's Rendering Debugger)
        bool secretPressed = keyboardInput != null && (keyboardInput.escapeKey.wasPressedThisFrame || keyboardInput.qKey.wasPressedThisFrame) && SecretKeysHeld(keyboardInput);
        if (secretPressed)
        {
            OpenManager();
        }
        else if (menuPressed && managerOpen)
        {
            CloseManager();
        }
        else if (menuPressed)
        {
            SetPaused(!isPaused);
        }
        if (!isPaused && keyboardInput != null && CheatPressed(keyboardInput))
        {
            DefeatPassedEnemies();
        }
        // the player's scripts come back one frame after the menu closes,
        // so the click on a menu button does not also swing the staff
        if (!isPaused && pausedScripts.Count > 0 && Time.frameCount > resumeFrame)
        {
            foreach (Behaviour playerScript in pausedScripts)
            {
                if (playerScript != null)
                {
                    playerScript.enabled = true;
                }
            }
            pausedScripts.Clear();
        }
        if (!isPaused && Time.time >= nextSaveTime)
        {
            nextSaveTime = Time.time + saveEvery;
            SaveSafeSpot();
        }
    }

    bool CheatPressed(Keyboard keyboardInput)
    {
        bool ctrlDown = keyboardInput.leftCtrlKey.isPressed || keyboardInput.rightCtrlKey.isPressed;
        bool altDown = keyboardInput.leftAltKey.isPressed || keyboardInput.rightAltKey.isPressed;
        bool xDown = keyboardInput.xKey.isPressed;
        // the keys can go down in any order: it fires the moment the last of the three goes down
        bool justPressed = keyboardInput.xKey.wasPressedThisFrame
            || keyboardInput.leftCtrlKey.wasPressedThisFrame || keyboardInput.rightCtrlKey.wasPressedThisFrame
            || keyboardInput.leftAltKey.wasPressedThisFrame || keyboardInput.rightAltKey.wasPressedThisFrame;
        return ctrlDown && altDown && xDown && justPressed;
    }

    // Ctrl, Alt and Shift all held down (left or right), for the secret Manager menu.
    bool SecretKeysHeld(Keyboard keyboardInput)
    {
        bool ctrlDown = keyboardInput.leftCtrlKey.isPressed || keyboardInput.rightCtrlKey.isPressed;
        bool altDown = keyboardInput.leftAltKey.isPressed || keyboardInput.rightAltKey.isPressed;
        bool shiftDown = keyboardInput.leftShiftKey.isPressed || keyboardInput.rightShiftKey.isPressed;
        return ctrlDown && altDown && shiftDown;
    }

    void OpenManager()
    {
        if (!showSpellDebug || managerOpen)
        {
            return;
        }
        managerFromPause = isPaused;
        SetPaused(true);
        managerOpen = true;
    }

    // Back (or Esc) goes back to wherever the Manager menu was opened from: the pause menu or the game.
    void CloseManager()
    {
        managerOpen = false;
        if (!managerFromPause)
        {
            SetPaused(false);
        }
    }

    // Defeats every enemy behind the player (to the left), so it counts as beaten.
    // Anything still locked in a cage is skipped.
    void DefeatPassedEnemies()
    {
        float playerX = playerHealth.transform.position.x;
        int defeatedCount = 0;
        List<Health> everyHealth = new List<Health>(Health.All);
        foreach (Health oneHealth in everyHealth)
        {
            if (oneHealth == null || oneHealth.team != Team.Enemy || oneHealth.IsDefeated || oneHealth.IsHeld)
            {
                continue;
            }
            if (oneHealth.transform.position.x >= playerX)
            {
                continue;   // still ahead of the player
            }
            oneHealth.DefeatNow();
            defeatedCount++;
        }
        shownNote = "Cheat: defeated " + defeatedCount + " enemies behind you.";
        noteUntil = Time.time + 2f;
    }

    // A spot is safe when the player is standing still on solid ground and is not hurt or defeated.
    void SaveSafeSpot()
    {
        if (playerHealth.IsDefeated || playerBody == null || playerCollider == null)
        {
            return;
        }
        if (Mathf.Abs(playerBody.linearVelocity.y) > 0.01f || Time.time - playerHealth.LastHurtTime < 1f)
        {
            return;
        }
        Bounds playerBox = playerCollider.bounds;
        Vector2 feetPoint = new Vector2(playerBox.center.x, playerBox.min.y + 0.02f);
        RaycastHit2D groundHit = Physics2D.Raycast(feetPoint, Vector2.down, 0.1f, LayerMask.GetMask("Ground"));
        if (groundHit.collider == null || groundHit.collider.isTrigger)
        {
            return;
        }
        Vector3 standSpot = playerHealth.transform.position;
        if (safeSpots.Count == 0)
        {
            safeSpots.Add(standSpot);   // the list can be empty right after a level loads
            return;
        }
        Vector3 lastSpot = safeSpots[safeSpots.Count - 1];
        if (Vector3.Distance(standSpot, lastSpot) < 0.3f)
        {
            return;
        }
        safeSpots.Add(standSpot);
        if (safeSpots.Count > 60)
        {
            safeSpots.RemoveAt(1);   // always keep the level start
        }
    }

    void SetPaused(bool wantPaused)
    {
        if (wantPaused == isPaused)
        {
            return;
        }
        isPaused = wantPaused;
        managerOpen = false;
        Time.timeScale = isPaused ? 0f : 1f;
        if (isPaused)
        {
            // stop the player's own scripts from reading the keys and the mouse while the menu is open
            pausedScripts.Clear();
            if (playerHealth != null)
            {
                foreach (Behaviour playerScript in playerHealth.GetComponents<Behaviour>())
                {
                    bool readsInput = playerScript is PlayerMovement || playerScript is MeleeAttack ||
                                      playerScript is SpellInput || playerScript is FireballCaster;
                    if (readsInput && playerScript.enabled)
                    {
                        playerScript.enabled = false;
                        pausedScripts.Add(playerScript);
                    }
                }
            }
            return;
        }
        resumeFrame = Time.frameCount;
    }

    void Unstuck()
    {
        Vector3 currentSpot = playerHealth.transform.position;
        Vector3 bestSpot = levelStart;
        for (int spotIndex = safeSpots.Count - 1; spotIndex >= 0; spotIndex--)
        {
            if (Vector3.Distance(safeSpots[spotIndex], currentSpot) >= unstuckDistance)
            {
                bestSpot = safeSpots[spotIndex];
                safeSpots.RemoveRange(spotIndex + 1, safeSpots.Count - spotIndex - 1);
                break;
            }
        }
        playerHealth.transform.position = bestSpot;
        if (playerBody != null)
        {
            playerBody.position = bestSpot;
            playerBody.linearVelocity = Vector2.zero;
        }
        Physics2D.SyncTransforms();
        SetPaused(false);
        shownNote = "Moved back to a safe spot.";
        noteUntil = Time.time + 2f;
    }

    void RestartLevel()
    {
        SetPaused(false);
        LoadingScreen.LoadScene(SceneManager.GetActiveScene().name);
    }

    void QuitGame()
    {
        SetPaused(false);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // A dark box with a yellow title and one line per key, like the Spell Controls box.
    void DrawKeysPanel(string panelTitle, string[] keyLines, float panelLeft, float panelTop, float panelWidth, int smallSize)
    {
        float lineHeight = Screen.height * 0.045f;
        float padding = Screen.width * 0.012f;
        float headerHeight = lineHeight * 1.1f;
        float boxHeight = headerHeight + keyLines.Length * lineHeight + padding * 2f;

        Color oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(panelLeft, panelTop - headerHeight, panelWidth, boxHeight), Texture2D.whiteTexture);
        GUI.color = oldColor;

        Rect headerArea = new Rect(panelLeft + padding, panelTop - headerHeight + padding * 0.5f, panelWidth - padding * 2f, headerHeight);
        ScreenText.Draw(headerArea, panelTitle, smallSize, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f), false);
        for (int lineIndex = 0; lineIndex < keyLines.Length; lineIndex++)
        {
            bool isDivider = keyLines[lineIndex].StartsWith("---");
            Color lineColor = isDivider ? new Color(0.8f, 0.8f, 0.8f) : Color.white;
            TextAnchor lineAlign = isDivider ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            Rect rowArea = new Rect(panelLeft + padding, panelTop + padding * 0.5f + lineIndex * lineHeight, panelWidth - padding * 2f, lineHeight);
            ScreenText.Draw(rowArea, keyLines[lineIndex], smallSize, lineAlign, lineColor, false);
        }
    }

    static readonly string[] playerKeys =
    {
        "Move: A / D or Left / Right",
        "Jump: Space",
        "Kneel: S or Down (hold)",
        "Wand shot: Left Click or V",
        "Shield: Shift (hold) / Left Bumper",
        "Menu: Esc or P"
    };

    static readonly string[] managerKeys =
    {
        "Open this menu: Ctrl+Alt+Shift+Esc",
        "   (or Ctrl+Alt+Shift+Q)",
        "Close it: Esc or Back",
        "--- Shortcut in the game ---",
        "Defeat passed enemies: Ctrl+Alt+X"
    };

    float DrawSpellControlsPanel(float panelLeft, float panelTop, float panelWidth, int smallSize)
    {
        float lineHeight = Screen.height * 0.042f;
        float padding = Screen.width * 0.012f;

        List<string> lines = new List<string>
        {
            "Cast Selected: Right Click",
            "Switch Spell: 1-4 / Scroll",
            "--- Quick Cast ---"
        };

        int slotCount = playerSpells != null ? Mathf.Min(playerSpells.SpellCount, QuickCastKeys.Length) : 0;
        if (slotCount > 0)
        {
            for (int i = 0; i < slotCount; i++)
            {
                string spellName = playerSpells.GetSpellName(i);
                string status = playerSpells.IsSpellUnlocked(i) ? "" : " (Locked)";
                lines.Add(QuickCastKeys[i] + " : " + spellName + status);
            }
        }
        else
        {
            lines.Add("B / N / M / , : Slots 1-4");
        }

        float headerHeight = lineHeight * 1.1f;
        float boxHeight = headerHeight + lines.Count * lineHeight + padding * 2f;

        Color oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(panelLeft, panelTop - headerHeight, panelWidth, boxHeight), Texture2D.whiteTexture);
        GUI.color = oldColor;

        Rect headerArea = new Rect(panelLeft + padding, panelTop - headerHeight + padding * 0.5f, panelWidth - padding * 2f, headerHeight);
        ScreenText.Draw(headerArea, "Spell Controls", smallSize, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f), false);

        for (int i = 0; i < lines.Count; i++)
        {
            Color lineColor = lines[i].StartsWith("---") ? new Color(0.8f, 0.8f, 0.8f) : Color.white;
            TextAnchor align = lines[i].StartsWith("---") ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            Rect rowArea = new Rect(panelLeft + padding, panelTop + padding * 0.5f + i * lineHeight, panelWidth - padding * 2f, lineHeight);
            ScreenText.Draw(rowArea, lines[i], smallSize, align, lineColor, false);
        }

        return (panelTop - headerHeight) + boxHeight;
    }

    void DrawAudioSettingsPanel(float panelLeft, float panelTop, float panelWidth, int smallSize)
    {
        float lineHeight = Screen.height * 0.04f;
        float sliderHeight = Screen.height * 0.03f;
        float padding = Screen.width * 0.012f;
        float headerHeight = lineHeight * 1.1f;
        float boxHeight = headerHeight + (lineHeight + sliderHeight) * 2f + padding * 2.5f;

        Color oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(panelLeft, panelTop, panelWidth, boxHeight), Texture2D.whiteTexture);
        GUI.color = oldColor;

        Rect headerArea = new Rect(panelLeft + padding, panelTop + padding * 0.4f, panelWidth - padding * 2f, headerHeight);
        ScreenText.Draw(headerArea, "Audio Options", smallSize, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f), false);

        float contentWidth = panelWidth - padding * 2f;
        float cursorY = panelTop + headerHeight + padding * 0.5f;

        // Music Volume Slider
        float currentMusic = MusicVolumeManager.CurrentVolume;
        string musicLabel = "Music Volume: " + Mathf.RoundToInt(currentMusic * 100f) + "%";
        ScreenText.Draw(new Rect(panelLeft + padding, cursorY, contentWidth, lineHeight), musicLabel, smallSize, TextAnchor.MiddleLeft, Color.white, false);
        cursorY += lineHeight;

        float newMusic = GUI.HorizontalSlider(new Rect(panelLeft + padding, cursorY, contentWidth, sliderHeight), currentMusic, 0f, 1f);
        if (!Mathf.Approximately(newMusic, currentMusic))
        {
            PlayerPrefs.SetFloat("MusicVolume", newMusic);
            PlayerPrefs.Save();
            MusicVolumeManager.ApplyVolumeToSceneMusic();
        }
        cursorY += sliderHeight + padding * 0.5f;

        // SFX Volume Slider
        float currentSfx = SFXVolumeManager.CurrentVolume;
        string sfxLabel = "SFX Volume: " + Mathf.RoundToInt(currentSfx * 100f) + "%";
        ScreenText.Draw(new Rect(panelLeft + padding, cursorY, contentWidth, lineHeight), sfxLabel, smallSize, TextAnchor.MiddleLeft, Color.white, false);
        cursorY += lineHeight;

        float newSfx = GUI.HorizontalSlider(new Rect(panelLeft + padding, cursorY, contentWidth, sliderHeight), currentSfx, 0f, 1f);
        if (!Mathf.Approximately(newSfx, currentSfx))
        {
            PlayerPrefs.SetFloat("SFXVolume", newSfx);
            PlayerPrefs.Save();
            SFXVolumeManager.ApplyVolumeToSceneSFX();
        }
    }

    // The Manager menu: smaller buttons for testing (spell switches, Invincible, Defeat Passed Enemies).
    void DrawManagerMenu(int smallSize)
    {
        int titleSize = ScreenText.SizeFor(0.07f);
        Rect titleArea = new Rect(0f, Screen.height * 0.1f, Screen.width, Screen.height * 0.1f);
        ScreenText.Draw(titleArea, "Manager", titleSize, TextAnchor.MiddleCenter, Color.white, false);

        float panelWidth = Screen.width * 0.27f;
        float panelLeft = (Screen.width - panelWidth) * 0.5f;
        float rowHeight = Screen.height * 0.06f;
        float rowGap = rowHeight * 1.2f;
        float rowTop = Screen.height * 0.26f;
        float smallGap = Screen.width * 0.01f;
        float halfWidth = (panelWidth - smallGap) * 0.5f;

        GUIStyle smallButtonStyle = new GUIStyle(GUI.skin.button);
        smallButtonStyle.fontSize = ScreenText.SizeFor(0.024f);
        smallButtonStyle.fontStyle = FontStyle.Bold;

        // spell switches
        if (playerSpells != null && playerSpells.SpellCount > 0)
        {
            Rect spellsHeader = new Rect(panelLeft, rowTop - rowHeight * 0.9f, panelWidth, rowHeight * 0.8f);
            ScreenText.Draw(spellsHeader, "Spells", smallSize, TextAnchor.MiddleCenter, Color.yellow, false);
            for (int spellIndex = 0; spellIndex < playerSpells.SpellCount; spellIndex++)
            {
                string spellName = playerSpells.GetSpellName(spellIndex);
                bool spellUnlocked = playerSpells.IsSpellUnlocked(spellIndex);
                string spellLabel = spellName + (spellUnlocked ? ": ON" : ": OFF");
                if (GUI.Button(new Rect(panelLeft, rowTop, panelWidth, rowHeight), spellLabel, smallButtonStyle))
                {
                    playerSpells.SetSpellUnlockedDebug(spellIndex, !spellUnlocked);
                }
                rowTop += rowGap;
            }
            if (GUI.Button(new Rect(panelLeft, rowTop, halfWidth, rowHeight), "Unlock All", smallButtonStyle))
            {
                for (int spellIndex = 0; spellIndex < playerSpells.SpellCount; spellIndex++)
                {
                    playerSpells.SetSpellUnlockedDebug(spellIndex, true);
                }
            }
            if (GUI.Button(new Rect(panelLeft + halfWidth + smallGap, rowTop, halfWidth, rowHeight), "Lock All", smallButtonStyle))
            {
                for (int spellIndex = 0; spellIndex < playerSpells.SpellCount; spellIndex++)
                {
                    playerSpells.SetSpellUnlockedDebug(spellIndex, false);
                }
            }
            rowTop += rowGap * 1.9f;
        }

        // player
        Rect playerHeader = new Rect(panelLeft, rowTop - rowHeight * 0.9f, panelWidth, rowHeight * 0.8f);
        ScreenText.Draw(playerHeader, "Player", smallSize, TextAnchor.MiddleCenter, Color.yellow, false);
        string invincibleLabel = "Invincible: Off";
        if (Health.playerInvincible)
        {
            invincibleLabel = "Invincible: On";
        }
        if (GUI.Button(new Rect(panelLeft, rowTop, panelWidth, rowHeight), invincibleLabel, smallButtonStyle))
        {
            Health.playerInvincible = !Health.playerInvincible;
            // turning it off with no health left: back to 1 health so the next hit is not a surprise defeat
            if (!Health.playerInvincible && playerHealth != null && playerHealth.CurrentHealth <= 0)
            {
                playerHealth.GainHealth(1);
            }
        }
        rowTop += rowGap;
        // same as the Ctrl+Alt+X cheat; closes the menu so the "defeated" note shows
        if (GUI.Button(new Rect(panelLeft, rowTop, panelWidth, rowHeight), "Defeat Passed Enemies", smallButtonStyle))
        {
            DefeatPassedEnemies();
            SetPaused(false);
            return;
        }
        rowTop += rowGap * 1.5f;

        if (GUI.Button(new Rect(panelLeft, rowTop, panelWidth, rowHeight), "Back", smallButtonStyle))
        {
            CloseManager();
        }
        Rect helpArea = new Rect(0f, rowTop + rowGap * 1.1f, Screen.width, Screen.height * 0.05f);
        ScreenText.Draw(helpArea, "Esc or Back closes this menu.", smallSize, TextAnchor.MiddleCenter, Color.white, false);

        float sidePanelWidth = Screen.width * 0.28f;
        float sideTop = Screen.height * 0.26f;
        DrawKeysPanel("Manager Keys", managerKeys, panelLeft + panelWidth + Screen.width * 0.03f, sideTop, sidePanelWidth, smallSize);
    }

    void OnGUI()
    {
        if (playerHealth == null)
        {
            return;
        }
        int smallSize = ScreenText.SizeFor(0.022f);
        if (!isPaused)
        {
            Rect hintArea = new Rect(0f, Screen.height * 0.01f, Screen.width - Screen.width * 0.01f, Screen.height * 0.05f);
            // the HUD box shows the Esc hint now (this one is only used if the HUD is missing)
            if (!PlayerHud.IsShowing)
            {
                ScreenText.Draw(hintArea, "Esc: Menu", smallSize, TextAnchor.UpperRight, new Color(1f, 1f, 1f, 0.7f), false);
            }
            if (Health.playerInvincible)
            {
                Rect invincibleArea = new Rect(0f, Screen.height * 0.05f, Screen.width - Screen.width * 0.01f, Screen.height * 0.05f);
                ScreenText.Draw(invincibleArea, "INVINCIBLE", smallSize, TextAnchor.UpperRight, Color.yellow, false);
            }
            if (Time.time < noteUntil)
            {
                Rect noteArea = new Rect(0f, Screen.height * 0.2f, Screen.width, Screen.height * 0.06f);
                ScreenText.Draw(noteArea, shownNote, ScreenText.SizeFor(0.03f), TextAnchor.MiddleCenter, Color.white, true);
            }
            return;
        }

        // dark see-through cover over the game
        Color oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = oldColor;

        if (managerOpen)
        {
            DrawManagerMenu(smallSize);
            return;
        }

        int titleSize = ScreenText.SizeFor(0.07f);
        Rect titleArea = new Rect(0f, Screen.height * 0.16f, Screen.width, Screen.height * 0.1f);
        ScreenText.Draw(titleArea, "Paused", titleSize, TextAnchor.MiddleCenter, Color.white, false);

        float buttonWidth = Screen.width * 0.26f;
        float buttonHeight = Screen.height * 0.075f;
        float buttonLeft = (Screen.width - buttonWidth) * 0.5f;
        float buttonTop = Screen.height * 0.32f;
        float buttonGap = buttonHeight * 1.3f;
        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = ScreenText.SizeFor(0.032f);
        buttonStyle.fontStyle = FontStyle.Bold;

        if (GUI.Button(new Rect(buttonLeft, buttonTop, buttonWidth, buttonHeight), "Resume", buttonStyle))
        {
            SetPaused(false);
        }
        if (GUI.Button(new Rect(buttonLeft, buttonTop + buttonGap, buttonWidth, buttonHeight), "Unstuck", buttonStyle))
        {
            Unstuck();
        }
        int nextRow = 2;
        if (GUI.Button(new Rect(buttonLeft, buttonTop + buttonGap * nextRow, buttonWidth, buttonHeight), "Restart Level", buttonStyle))
        {
            RestartLevel();
        }
        nextRow = nextRow + 1;
        if (GUI.Button(new Rect(buttonLeft, buttonTop + buttonGap * nextRow, buttonWidth, buttonHeight), "Quit Game", buttonStyle))
        {
            QuitGame();
        }
        float helpTop = buttonTop + buttonGap * (nextRow + 0.85f);
        float helpLineHeight = Screen.height * 0.032f;
        ScreenText.Draw(new Rect(0f, helpTop, Screen.width, helpLineHeight), "Unstuck moves you back to", smallSize, TextAnchor.MiddleCenter, Color.white, false);
        ScreenText.Draw(new Rect(0f, helpTop + helpLineHeight, Screen.width, helpLineHeight), "the last place you stood safely.", smallSize, TextAnchor.MiddleCenter, Color.white, false);

        float sidePanelWidth = Screen.width * 0.28f;
        float leftPanelX = buttonLeft - sidePanelWidth - Screen.width * 0.03f;
        float spellBoxBottom = DrawSpellControlsPanel(leftPanelX, buttonTop, sidePanelWidth, smallSize);
        DrawAudioSettingsPanel(leftPanelX, spellBoxBottom + Screen.height * 0.02f, sidePanelWidth, smallSize);
        DrawKeysPanel("Controls", playerKeys, buttonLeft + buttonWidth + Screen.width * 0.03f, buttonTop, sidePanelWidth, smallSize);
    }
}