using System.Collections.Generic;
using UnityEngine;

// One kind of trap in the levels and the health it takes from the mage.
[System.Serializable]
public class HazardEntry
{
    [Tooltip("The trap's name in the level, without its number (Fire Pit 4 is Fire Pit).")]
    public string hazardName = "";
    [Tooltip("Where it is found (only a note, the game does not use it).")]
    public string foundIn = "";
    [Tooltip("Health it takes from the mage each time it hurts him.")]
    public int damageToMage = 1;

    public HazardEntry()
    {
    }

    public HazardEntry(string newName, string newFoundIn, int newDamage)
    {
        hazardName = newName;
        foundIn = newFoundIn;
        damageToMage = newDamage;
    }
}

// The traps (spikes, fire pits, falling rocks) and the Level 3 stone rain.
// Change them on the "Hazard Settings" file in Assets/Resources/Settings (click it and use the Inspector).
[CreateAssetMenu(fileName = "Hazard Settings", menuName = "Dragon's Toll/Hazard Settings")]
public class HazardSettings : ScriptableObject
{
    public List<HazardEntry> hazards = DefaultHazards();

    [Header("Level 3 Stone Rain")]
    [Tooltip("Shortest and longest wait between the stones thrown at the mage in Level 3, in seconds.")]
    public float stoneRainShortestGap = 2.5f;
    public float stoneRainLongestGap = 4.5f;
    [Tooltip("Health a stone takes when it hits.")]
    public int stoneRainDamage = 2;

    static HazardSettings loadedSettings;

    // The Hazard Settings file (or these numbers, if the file is missing).
    public static HazardSettings Current
    {
        get
        {
            if (loadedSettings == null)
            {
                loadedSettings = Resources.Load<HazardSettings>("Settings/Hazard Settings");
                if (loadedSettings == null)
                {
                    Debug.LogWarning("Hazard Settings file not found in Assets/Resources/Settings, using the numbers in HazardSettings.cs.");
                    loadedSettings = CreateInstance<HazardSettings>();
                }
            }
            return loadedSettings;
        }
    }

    // The trap's line on the list, or null if it is not on it.
    public HazardEntry EntryFor(string trapName)
    {
        string trapKey = NameKey(trapName);
        foreach (HazardEntry oneEntry in hazards)
        {
            if (NameKey(oneEntry.hazardName) == trapKey)
            {
                return oneEntry;
            }
        }
        return null;
    }

    // Letters only, in lower case: "Pop Up Spikes 3" and "Pop Up Spikes" both become "popupspikes".
    static string NameKey(string fullName)
    {
        if (string.IsNullOrEmpty(fullName))
        {
            return "";
        }
        System.Text.StringBuilder keyBuilder = new System.Text.StringBuilder();
        foreach (char oneLetter in fullName.ToLower())
        {
            if (oneLetter >= 'a' && oneLetter <= 'z')
            {
                keyBuilder.Append(oneLetter);
            }
        }
        return keyBuilder.ToString();
    }

    // The numbers the levels used before this file was made.
    static List<HazardEntry> DefaultHazards()
    {
        List<HazardEntry> defaultList = new List<HazardEntry>();
        defaultList.Add(new HazardEntry("Fire Pit", "Level 2", 2));
        defaultList.Add(new HazardEntry("Hot Spikes", "Level 2", 1));
        defaultList.Add(new HazardEntry("Ember Spike Ball", "Level 2", 1));
        defaultList.Add(new HazardEntry("Pop Up Spikes", "Level 3", 1));
        defaultList.Add(new HazardEntry("Thorn Patch", "Level 3", 1));
        defaultList.Add(new HazardEntry("Thorn Pit", "Level 3", 1));
        defaultList.Add(new HazardEntry("Falling Rock", "Level 3", 2));
        return defaultList;
    }
}
