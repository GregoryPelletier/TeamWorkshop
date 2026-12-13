using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// The pause menu. Press Esc, P, or Gamepad Start in any level to open it.
//   Resume        goes back to the game.
//   Unstuck       moves the player back to the last safe spot they stood on (the U key does this too, without the menu).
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

    // Gamepad navigation state (0..3 = Resume/Unstuck/Restart/Quit, 4 = Music slider, 5 = SFX slider)
    int pauseIndex;
    int managerIndex;
    float nextNavTime;
    float nextSliderStepTime;
    // the mouse picks the button it is over, so the mouse and keys never highlight two different buttons
    readonly Rect[] pauseRects = new Rect[4];   // where the four buttons were drawn, for the mouse
    int soundIndex = -1;

    static readonly string[] QuickCastKeys = { "B", "N", "M", "," };
    static readonly Color FocusHighlightColor = new Color(1f, 0.85f, 0.3f, 0.95f);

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
        Gamepad gamepadInput = Gamepad.current;

        bool menuPressed =
            (keyboardInput != null && (keyboardInput.escapeKey.wasPressedThisFrame || keyboardInput.pKey.wasPressedThisFrame)) ||
            (gamepadInput != null && gamepadInput.startButton.wasPressedThisFrame);

        bool gamepadBackPressed = gamepadInput != null && gamepadInput.buttonEast.wasPressedThisFrame;

        // Windows can keep Esc for itself while Alt is held, so Q works the same way (Backspace is taken by Unity's Rendering Debugger)
        bool secretPressed = keyboardInput != null && (keyboardInput.escapeKey.wasPressedThisFrame || keyboardInput.qKey.wasPressedThisFrame) && SecretKeysHeld(keyboardInput);
        if (secretPressed)
        {
            OpenManager();
        }
        else if ((menuPressed || gamepadBackPressed) && managerOpen)
        {
            CloseManager();
        }
        else if (menuPressed)
        {
            SetPaused(!isPaused);
        }
        else if (isPaused && gamepadBackPressed)
        {
            SetPaused(false);
        }

        if (isPaused && gamepadInput != null)
        {
            HandleGamepadNavigation(gamepadInput);
        }
        if (isPaused && !managerOpen && keyboardInput != null)
        {
            HandleKeyboardNavigation(keyboardInput);
        }
        if (isPaused && !managerOpen && Mouse.current != null)
        {
            HandleMouse(Mouse.current);
        }
        if (!isPaused && keyboardInput != null && keyboardInput.uKey.wasPressedThisFrame && !playerHealth.IsDefeated)
        {
            Unstuck();
        }

        if (!isPaused && keyboardInput != null && CheatPressed(keyboardInput))
        {
            DefeatPassedEnemies();
        }
        // the player's scripts come back one frame after the menu closes,
        // so the click or button press on a menu button does not also swing the staff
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

    int GetVerticalMove(Gamepad pad)
    {
        bool upJustPressed = pad.dpad.up.wasPressedThisFrame;
        bool downJustPressed = pad.dpad.down.wasPressedThisFrame;
        if (upJustPressed)
        {
            nextNavTime = Time.unscaledTime + 0.35f;
            return -1;
        }
        if (downJustPressed)
        {
            nextNavTime = Time.unscaledTime + 0.35f;
            return 1;
        }

        float stickY = pad.leftStick.y.ReadValue();
        bool heldUp = pad.dpad.up.isPressed || stickY > 0.55f;
        bool heldDown = pad.dpad.down.isPressed || stickY < -0.55f;

        if (!heldUp && !heldDown)
        {
            nextNavTime = 0f;
            return 0;
        }
        if (Time.unscaledTime >= nextNavTime)
        {
            nextNavTime = Time.unscaledTime + 0.18f;
            return heldUp ? -1 : 1;
        }
        return 0;
    }

    float GetHorizontalHold(Gamepad pad)
    {
        if (pad.dpad.left.wasPressedThisFrame)
        {
            nextSliderStepTime = Time.unscaledTime + 0.3f;
            return -1f;
        }
        if (pad.dpad.right.wasPressedThisFrame)
        {
            nextSliderStepTime = Time.unscaledTime + 0.3f;
            return 1f;
        }

        float stickX = pad.leftStick.x.ReadValue();
        bool heldLeft = pad.dpad.left.isPressed || stickX < -0.45f;
        bool heldRight = pad.dpad.right.isPressed || stickX > 0.45f;

        if (!heldLeft && !heldRight)
        {
            nextSliderStepTime = 0f;
            return 0f;
        }
        if (Time.unscaledTime >= nextSliderStepTime)
        {
            nextSliderStepTime = Time.unscaledTime + 0.08f;
            return heldLeft ? -1f : 1f;
        }
        return 0f;
    }

    void HandleGamepadNavigation(Gamepad pad)
    {
        int verticalDir = GetVerticalMove(pad);
        bool submitPressed = pad.buttonSouth.wasPressedThisFrame;

        if (managerOpen)
        {
            int spellCount = (playerSpells != null && playerSpells.SpellCount > 0) ? playerSpells.SpellCount : 0;
            // Items: [0..spellCount-1] spells, (if spellCount>0: Unlock All, Lock All), Invincible, Defeat Passed Enemies, Back
            int totalManagerItems = (spellCount > 0 ? spellCount + 2 : 0) + 3;
            if (verticalDir != 0)
            {
                managerIndex = (managerIndex + verticalDir + totalManagerItems) % totalManagerItems;
            }
            if (submitPressed)
            {
                ActivateManagerItem(managerIndex, spellCount);
            }
            return;
        }

        // Main Pause Menu: 0=Resume, 1=Unstuck, 2=Restart Level, 3=Quit Game, 4=Music Slider, 5=SFX Slider
        const int totalPauseItems = 6;
        if (verticalDir != 0)
        {
            pauseIndex = (pauseIndex + verticalDir + totalPauseItems) % totalPauseItems;
        }

        // Allow Left/Right to jump between the center column (0..3) and the Audio sliders (4..5)
        if (pauseIndex <= 3 && (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame))
        {
            pauseIndex = 4;
        }
        else if (pauseIndex >= 4)
        {
            float sliderDelta = GetHorizontalHold(pad) * 0.05f;
            if (!Mathf.Approximately(sliderDelta, 0f))
            {
                if (pauseIndex == 4)
                {
                    float updatedMusic = Mathf.Clamp01(MusicVolumeManager.CurrentVolume + sliderDelta);
                    PlayerPrefs.SetFloat("MusicVolume", updatedMusic);
                    PlayerPrefs.Save();
                    MusicVolumeManager.ApplyVolumeToSceneMusic();
                }
                else
                {
                    float updatedSfx = Mathf.Clamp01(SFXVolumeManager.CurrentVolume + sliderDelta);
                    PlayerPrefs.SetFloat("SFXVolume", updatedSfx);
                    PlayerPrefs.Save();
                    SFXVolumeManager.ApplyVolumeToSceneSFX();
                }
            }
        }

        if (submitPressed)
        {
            ActivatePauseItem(pauseIndex);
        }
    }

    // Up and Down (or W and S) move between the four buttons, Enter presses the chosen one.
    void HandleKeyboardNavigation(Keyboard keys)
    {
        bool upPressed = keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame;
        bool downPressed = keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame;
        if (upPressed)
        {
            pauseIndex = pauseIndex <= 0 || pauseIndex > 3 ? 3 : pauseIndex - 1;
        }
        if (downPressed)
        {
            pauseIndex = pauseIndex >= 3 ? 0 : pauseIndex + 1;
        }
        if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
        {
            ActivatePauseItem(pauseIndex);
        }
    }

    void ActivatePauseItem(int itemIndex)
    {
        if (itemIndex > 3)
        {
            return;
        }
        PlayerMana.PlaySound("MenuClick", 0.6f);
        switch (itemIndex)
        {
            case 0:
                SetPaused(false);
                break;
            case 1:
                Unstuck();
                break;
            case 2:
                RestartLevel();
                break;
            case 3:
                QuitGame();
                break;
        }
    }

    // Remembers where a button was drawn, so the mouse can choose it.
    void FollowMouse(Rect itemRect, int itemIndex)
    {
        pauseRects[itemIndex] = itemRect;
    }

    // When the mouse moves onto a button, that button becomes the chosen one (and gets the outline).
    void HandleMouse(Mouse pointer)
    {
        if (pointer.delta.ReadValue().sqrMagnitude < 0.25f)
        {
            return;
        }
        Vector2 screenSpot = pointer.position.ReadValue();
        Vector2 guiSpot = new Vector2(screenSpot.x, Screen.height - screenSpot.y);   // the menu measures from the top
        for (int itemIndex = 0; itemIndex < pauseRects.Length; itemIndex++)
        {
            if (pauseRects[itemIndex].Contains(guiSpot))
            {
                pauseIndex = itemIndex;
            }
        }
    }

    void ActivateManagerItem(int index, int spellCount)
    {
        int cursor = index;
        if (spellCount > 0)
        {
            if (cursor < spellCount)
            {
                bool unlocked = playerSpells.IsSpellUnlocked(cursor);
                playerSpells.SetSpellUnlockedDebug(cursor, !unlocked);
                return;
            }
            cursor -= spellCount;
            if (cursor == 0)
            {
                for (int i = 0; i < spellCount; i++)
                {
                    playerSpells.SetSpellUnlockedDebug(i, true);
                }
                return;
            }
            if (cursor == 1)
            {
                for (int i = 0; i < spellCount; i++)
                {
                    playerSpells.SetSpellUnlockedDebug(i, false);
                }
                return;
            }
            cursor -= 2;
        }

        if (cursor == 0)
        {
            Health.playerInvincible = !Health.playerInvincible;
            if (!Health.playerInvincible && playerHealth != null && playerHealth.CurrentHealth <= 0)
            {
                playerHealth.GainHealth(1);
            }
        }
        else if (cursor == 1)
        {
            DefeatPassedEnemies();
            SetPaused(false);
        }
        else if (cursor == 2)
        {
            CloseManager();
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
        managerIndex = 0;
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
        pauseIndex = 0;
        managerIndex = 0;
        nextNavTime = 0f;
        nextSliderStepTime = 0f;
        Time.timeScale = isPaused ? 0f : 1f;
        soundIndex = 0;   // no tick for the button that is chosen when the menu opens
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

    void DrawFocusOutline(Rect targetRect)
    {
        float border = Mathf.Max(3f, Screen.height * 0.005f);
        Color oldColor = GUI.color;
        GUI.color = FocusHighlightColor;
        GUI.DrawTexture(new Rect(targetRect.x - border, targetRect.y - border, targetRect.width + border * 2f, border), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(targetRect.x - border, targetRect.yMax, targetRect.width + border * 2f, border), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(targetRect.x - border, targetRect.y, border, targetRect.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(targetRect.xMax, targetRect.y, border, targetRect.height), Texture2D.whiteTexture);
        GUI.color = oldColor;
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
        "Move: A / D or Left Stick",
        "Jump: Space or A / Cross",
        "Kneel: hold S / Down, or tap C",
        "Wand shot: Click, V, or X / Sq",
        "Shield: hold Shift / Left Bumper",
        "   (you can walk with it up)",
        "Unstuck: U",
        "Show controls: H",
        "Menu: Esc, P, or Start"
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
            "Cast Selected: Right Click / B / RT",
            "Switch Spell: 1-4 / Scroll / RB / R-Stick",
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

        // Music Volume Slider (pauseIndex == 4)
        float currentMusic = MusicVolumeManager.CurrentVolume;
        string musicLabel = "Music Volume: " + Mathf.RoundToInt(currentMusic * 100f) + "%";
        Rect musicFocusRect = new Rect(panelLeft + padding * 0.6f, cursorY, panelWidth - padding * 1.2f, lineHeight + sliderHeight);
        if (pauseIndex == 4)
        {
            DrawFocusOutline(musicFocusRect);
        }
        ScreenText.Draw(new Rect(panelLeft + padding, cursorY, contentWidth, lineHeight), musicLabel, smallSize, TextAnchor.MiddleLeft, pauseIndex == 4 ? FocusHighlightColor : Color.white, false);
        cursorY += lineHeight;

        float newMusic = GUI.HorizontalSlider(new Rect(panelLeft + padding, cursorY, contentWidth, sliderHeight), currentMusic, 0f, 1f);
        if (!Mathf.Approximately(newMusic, currentMusic))
        {
            pauseIndex = 4;
            PlayerPrefs.SetFloat("MusicVolume", newMusic);
            PlayerPrefs.Save();
            MusicVolumeManager.ApplyVolumeToSceneMusic();
        }
        cursorY += sliderHeight + padding * 0.5f;

        // SFX Volume Slider (pauseIndex == 5)
        float currentSfx = SFXVolumeManager.CurrentVolume;
        string sfxLabel = "SFX Volume: " + Mathf.RoundToInt(currentSfx * 100f) + "%";
        Rect sfxFocusRect = new Rect(panelLeft + padding * 0.6f, cursorY, panelWidth - padding * 1.2f, lineHeight + sliderHeight);
        if (pauseIndex == 5)
        {
            DrawFocusOutline(sfxFocusRect);
        }
        ScreenText.Draw(new Rect(panelLeft + padding, cursorY, contentWidth, lineHeight), sfxLabel, smallSize, TextAnchor.MiddleLeft, pauseIndex == 5 ? FocusHighlightColor : Color.white, false);
        cursorY += lineHeight;

        float newSfx = GUI.HorizontalSlider(new Rect(panelLeft + padding, cursorY, contentWidth, sliderHeight), currentSfx, 0f, 1f);
        if (!Mathf.Approximately(newSfx, currentSfx))
        {
            pauseIndex = 5;
            PlayerPrefs.SetFloat("SFXVolume", newSfx);
            PlayerPrefs.Save();
            SFXVolumeManager.ApplyVolumeToSceneSFX();
        }
    }

    // The Manager menu: smaller buttons for testing (spell switches, Invincible, Defeat Passed Enemies).
    void DrawManagerMenu(int smallSize)
    {
        if (Event.current.type == EventType.Repaint)
        {
            if (soundIndex != pauseIndex)
            {
                if (soundIndex >= 0)
                {
                    PlayerMana.PlaySound("MenuHover", 0.45f);
                }
                soundIndex = pauseIndex;
            }
        }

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

        int itemCursor = 0;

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
                Rect spellRect = new Rect(panelLeft, rowTop, panelWidth, rowHeight);
                if (managerIndex == itemCursor)
                {
                    DrawFocusOutline(spellRect);
                }
                if (GUI.Button(spellRect, spellLabel, smallButtonStyle))
                {
                    managerIndex = itemCursor;
                    playerSpells.SetSpellUnlockedDebug(spellIndex, !spellUnlocked);
                }
                itemCursor++;
                rowTop += rowGap;
            }
            Rect unlockAllRect = new Rect(panelLeft, rowTop, halfWidth, rowHeight);
            if (managerIndex == itemCursor)
            {
                DrawFocusOutline(unlockAllRect);
            }
            if (GUI.Button(unlockAllRect, "Unlock All", smallButtonStyle))
            {
                managerIndex = itemCursor;
                for (int spellIndex = 0; spellIndex < playerSpells.SpellCount; spellIndex++)
                {
                    playerSpells.SetSpellUnlockedDebug(spellIndex, true);
                }
            }
            itemCursor++;

            Rect lockAllRect = new Rect(panelLeft + halfWidth + smallGap, rowTop, halfWidth, rowHeight);
            if (managerIndex == itemCursor)
            {
                DrawFocusOutline(lockAllRect);
            }
            if (GUI.Button(lockAllRect, "Lock All", smallButtonStyle))
            {
                managerIndex = itemCursor;
                for (int spellIndex = 0; spellIndex < playerSpells.SpellCount; spellIndex++)
                {
                    playerSpells.SetSpellUnlockedDebug(spellIndex, false);
                }
            }
            itemCursor++;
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
        Rect invincibleRect = new Rect(panelLeft, rowTop, panelWidth, rowHeight);
        if (managerIndex == itemCursor)
        {
            DrawFocusOutline(invincibleRect);
        }
        if (GUI.Button(invincibleRect, invincibleLabel, smallButtonStyle))
        {
            managerIndex = itemCursor;
            Health.playerInvincible = !Health.playerInvincible;
            // turning it off with no health left: back to 1 health so the next hit is not a surprise defeat
            if (!Health.playerInvincible && playerHealth != null && playerHealth.CurrentHealth <= 0)
            {
                playerHealth.GainHealth(1);
            }
        }
        itemCursor++;
        rowTop += rowGap;

        // same as the Ctrl+Alt+X cheat; closes the menu so the "defeated" note shows
        Rect defeatRect = new Rect(panelLeft, rowTop, panelWidth, rowHeight);
        if (managerIndex == itemCursor)
        {
            DrawFocusOutline(defeatRect);
        }
        if (GUI.Button(defeatRect, "Defeat Passed Enemies", smallButtonStyle))
        {
            managerIndex = itemCursor;
            DefeatPassedEnemies();
            SetPaused(false);
            return;
        }
        itemCursor++;
        rowTop += rowGap * 1.5f;

        Rect backRect = new Rect(panelLeft, rowTop, panelWidth, rowHeight);
        if (managerIndex == itemCursor)
        {
            DrawFocusOutline(backRect);
        }
        if (GUI.Button(backRect, "Back", smallButtonStyle))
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
                ScreenText.Draw(hintArea, "Esc / Start: Menu", smallSize, TextAnchor.UpperRight, new Color(1f, 1f, 1f, 0.7f), false);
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

        Rect resumeRect = new Rect(buttonLeft, buttonTop, buttonWidth, buttonHeight);
        FollowMouse(resumeRect, 0);
        if (pauseIndex == 0)
        {
            DrawFocusOutline(resumeRect);
        }
        if (GUI.Button(resumeRect, "Resume", buttonStyle))
        {
            ActivatePauseItem(0);
        }

        Rect unstuckRect = new Rect(buttonLeft, buttonTop + buttonGap, buttonWidth, buttonHeight);
        FollowMouse(unstuckRect, 1);
        if (pauseIndex == 1)
        {
            DrawFocusOutline(unstuckRect);
        }
        if (GUI.Button(unstuckRect, "Unstuck (U)", buttonStyle))
        {
            ActivatePauseItem(1);
        }

        int nextRow = 2;
        Rect restartRect = new Rect(buttonLeft, buttonTop + buttonGap * nextRow, buttonWidth, buttonHeight);
        FollowMouse(restartRect, 2);
        if (pauseIndex == 2)
        {
            DrawFocusOutline(restartRect);
        }
        if (GUI.Button(restartRect, "Restart Level", buttonStyle))
        {
            ActivatePauseItem(2);
        }

        nextRow = nextRow + 1;
        Rect quitRect = new Rect(buttonLeft, buttonTop + buttonGap * nextRow, buttonWidth, buttonHeight);
        FollowMouse(quitRect, 3);
        if (pauseIndex == 3)
        {
            DrawFocusOutline(quitRect);
        }
        if (GUI.Button(quitRect, "Quit Game", buttonStyle))
        {
            ActivatePauseItem(3);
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