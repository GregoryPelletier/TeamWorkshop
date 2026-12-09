using System.Collections.Generic;
using UnityEngine;

// Keeps track of which spells the player owns and which one is selected.
// This is the one place a HUD or a save system would read from.
public class SpellTracker : MonoBehaviour
{
    // Each level fills these in on the Player. A spell can be unlocked by a creature (Source Creatures)
    // or by a spell orb (SpellPickup calls UnlockSpell).
    [SerializeField] private string[] spellNames = { "Magic Bolt", "Fireball", "Rock Throw" };
    [SerializeField] private string[] sourceCreatures = { "", "Fire Imp", "Stone Golem" };
    [SerializeField] private bool[] spellUnlocked = { true, false, false };
    private int selectedIndex = 0;

    // Secret spells stay off the spell list until the player has found them once.
    [SerializeField] private string[] secretSpells = { "Root Crush" };
    private HashSet<string> foundSecrets = new HashSet<string>();

    // Spells the player has won for good (by beating the level's boss). They stay learned in every later level.
    private static HashSet<string> keptSpells = new HashSet<string>();

    private void Start()
    {
        // spells won in earlier levels are already learned here
        for (int loopIndex = 0; loopIndex < spellNames.Length; loopIndex++)
        {
            if (keptSpells.Contains(spellNames[loopIndex]))
            {
                spellUnlocked[loopIndex] = true;
            }
            if (spellUnlocked[loopIndex])
            {
                foundSecrets.Add(spellNames[loopIndex]);
            }
        }
        if (HasAnyUnlocked() && !spellUnlocked[selectedIndex])
        {
            SelectNextSpell(1);
        }
    }

    // The spell is the player's for good: it can no longer be lost and it carries on to the next levels.
    public void KeepSpell(string spellName)
    {
        keptSpells.Add(spellName);
    }

    public bool IsKept(string spellName)
    {
        return keptSpells.Contains(spellName);
    }

    // The name of the spell in this slot (0, 1 or 2), or "" if there is none or it is still locked.
    public string SpellNameIfUnlocked(int spellSlot)
    {
        if (spellSlot < 0 || spellSlot >= spellNames.Length || !spellUnlocked[spellSlot])
        {
            return "";
        }
        return spellNames[spellSlot];
    }

    // Which slot (0, 1 or 2) holds this spell, or -1.
    public int SlotOf(string spellName)
    {
        for (int loopIndex = 0; loopIndex < spellNames.Length; loopIndex++)
        {
            if (spellNames[loopIndex] == spellName)
            {
                return loopIndex;
            }
        }
        return -1;
    }

    // Called by a creature when it is defeated.
    public void CreatureDefeated(string creatureType)
    {
        for (int loopIndex = 0; loopIndex < sourceCreatures.Length; loopIndex++)
        {
            if (sourceCreatures[loopIndex] == creatureType)
            {
                if (spellUnlocked[loopIndex])
                {
                    Debug.Log("Duplicate ignored: " + spellNames[loopIndex] + " is already unlocked from " + creatureType + ".");
                }
                else
                {
                    spellUnlocked[loopIndex] = true;
                    foundSecrets.Add(spellNames[loopIndex]);
                    Debug.Log("Spell stolen: " + spellNames[loopIndex] + " from " + creatureType + "!");
                }
            }
        }
    }

    // Called by a spell orb. Unlocks the spell with this name and selects it. Returns false if there is no such spell.
    public bool UnlockSpell(string spellName)
    {
        for (int loopIndex = 0; loopIndex < spellNames.Length; loopIndex++)
        {
            if (spellNames[loopIndex] == spellName)
            {
                spellUnlocked[loopIndex] = true;
                foundSecrets.Add(spellName);
                selectedIndex = loopIndex;
                Debug.Log("Spell unlocked: " + spellName);
                return true;
            }
        }
        return false;
    }

    // Called when the player loses a spell (health too low).
    public void LockSpell(string spellName)
    {
        if (keptSpells.Contains(spellName))
        {
            return;   // won for good, it cannot be lost any more
        }
        for (int loopIndex = 0; loopIndex < spellNames.Length; loopIndex++)
        {
            if (spellNames[loopIndex] == spellName)
            {
                spellUnlocked[loopIndex] = false;
            }
        }
        if (HasAnyUnlocked() && !spellUnlocked[selectedIndex])
        {
            SelectNextSpell(1);
        }
    }

    public bool HasAnyUnlocked()
    {
        for (int loopIndex = 0; loopIndex < spellUnlocked.Length; loopIndex++)
        {
            if (spellUnlocked[loopIndex])
            {
                return true;
            }
        }
        return false;
    }

    // The selected spell's name, or "" if it is locked.
    public string SelectedSpellName()
    {
        if (selectedIndex < 0 || selectedIndex >= spellNames.Length || !spellUnlocked[selectedIndex])
        {
            return "";
        }
        return spellNames[selectedIndex];
    }

    // Called by keys 1 to 3. spellIndex is 0, 1 or 2.
    public void SelectSpell(int spellIndex)
    {
        if (spellIndex < 0 || spellIndex >= spellNames.Length)
        {
            return;
        }
        if (!spellUnlocked[spellIndex])
        {
            Debug.Log(spellNames[spellIndex] + " is locked.");
            return;
        }
        selectedIndex = spellIndex;
        Debug.Log("Selected spell: " + spellNames[selectedIndex]);
    }

    // Called by the scroll wheel. stepDirection is 1 for up or -1 for down.
    public void SelectNextSpell(int stepDirection)
    {
        if (!HasAnyUnlocked())
        {
            return;   // nothing to pick (this would loop forever)
        }
        int nextIndex = selectedIndex;

        do
        {
            nextIndex = nextIndex + stepDirection;

            if (nextIndex >= spellNames.Length)
            {
                nextIndex = 0;
            }
            else if (nextIndex < 0)
            {
                nextIndex = spellNames.Length - 1;
            }
        }
        while (!spellUnlocked[nextIndex]);

        selectedIndex = nextIndex;
        Debug.Log("Selected spell: " + spellNames[selectedIndex]);
    }

    // The slot of the selected spell (0, 1, 2 or 3), for the HUD.
    public int SelectedSlot => selectedIndex;

    // True for a secret spell the player has not found yet, so the HUD leaves it out.
    public bool IsSecretHidden(int spellSlot)
    {
        return spellSlot >= 0 && spellSlot < spellNames.Length && IsHiddenSecret(spellSlot);
    }

    // True for a secret spell the player has not found yet, so the list leaves it out.
    private bool IsHiddenSecret(int spellSlot)
    {
        string spellName = spellNames[spellSlot];
        if (foundSecrets.Contains(spellName))
        {
            return false;
        }
        foreach (string secretName in secretSpells)
        {
            if (secretName == spellName)
            {
                return true;
            }
        }
        return false;
    }

    private void OnGUI()
    {
        // the HUD box shows the spells now (this list is only used if the HUD is missing)
        if (PlayerHud.IsShowing)
        {
            return;
        }
        // big enough to read on any screen, with an outline and a dark panel (see ScreenText)
        int spellSize = ScreenText.SizeFor(0.04f);
        float screenMargin = Screen.height * 0.025f;
        float lineHeight = spellSize * 1.55f;
        int lineNumber = 0;

        for (int loopIndex = 0; loopIndex < spellNames.Length; loopIndex++)
        {
            if (IsHiddenSecret(loopIndex))
            {
                continue;   // a secret nobody has found yet
            }
            string linePrefix = "";
            if (loopIndex == selectedIndex)
            {
                linePrefix = "> ";
            }

            string spellStatus = "(Locked)";
            if (spellUnlocked[loopIndex])
            {
                spellStatus = "(Unlocked)";
            }

            string labelText = linePrefix + spellNames[loopIndex] + " " + spellStatus;
            Color lineColor = new Color(0.75f, 0.75f, 0.75f);
            if (spellUnlocked[loopIndex])
            {
                lineColor = Color.white;
            }
            if (loopIndex == selectedIndex)
            {
                lineColor = new Color(1f, 0.85f, 0.3f);
            }
            Rect lineArea = new Rect(screenMargin, screenMargin + lineNumber * lineHeight, Screen.width * 0.5f, lineHeight);
            ScreenText.Draw(lineArea, labelText, spellSize, TextAnchor.MiddleLeft, lineColor, true);
            lineNumber++;
        }
    }

    public int SpellCount => Mathf.Min(spellNames.Length, spellUnlocked.Length);

    public string GetSpellName(int slot)
    {
        if (slot < 0 || slot >= spellNames.Length)
        {
            return "";
        }
        return spellNames[slot];
    }

    public bool IsSpellUnlocked(int slot)
    {
        return slot >= 0 && slot < spellUnlocked.Length && spellUnlocked[slot];
    }

    // Used by the pause menu debug panel to toggle any spell on or off (even kept or secret spells).
    public void SetSpellUnlockedDebug(int slot, bool unlocked)
    {
        if (slot < 0 || slot >= SpellCount)
        {
            return;
        }
        string spellName = spellNames[slot];
        spellUnlocked[slot] = unlocked;
        if (unlocked)
        {
            foundSecrets.Add(spellName);
            selectedIndex = slot;
        }
        else
        {
            keptSpells.Remove(spellName);
            if (HasAnyUnlocked() && !spellUnlocked[selectedIndex])
            {
                SelectNextSpell(1);
            }
        }
    }
}
