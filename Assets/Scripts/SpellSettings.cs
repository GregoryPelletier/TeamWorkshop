using UnityEngine;

// What each spell costs, and the damage the staff and each spell do to anything that is NOT on the
// Enemy Settings list (wooden gates, cages, jars and other props). Every enemy's own damage is on Enemy Settings.
// Change them on the "Spell Settings" file in Assets/Resources/Settings (click it and use the Inspector).
[CreateAssetMenu(fileName = "Spell Settings", menuName = "Dragon's Toll/Spell Settings")]
public class SpellSettings : ScriptableObject
{
    [Header("Mana Costs")]
    public float fireballCost = 20f;
    public float thunderstormCost = 20f;
    public float frostShatterCost = 20f;
    public float rootCrushCost = 20f;

    [Header("Normal Damage (gates, cages, props, anything not on Enemy Settings)")]
    [Tooltip("Damage of one staff swing or wand shot.")]
    public int staffDamage = 1;
    [Tooltip("Damage of one Fireball (bigger after Fireball upgrades).")]
    public float fireballDamage = 2f;
    [Tooltip("Damage of each Thunderstorm rain hit (the rain hits many times while the cloud is up).")]
    public int thunderstormRainDamage = 1;
    [Tooltip("Damage of each Thunderstorm lightning bolt.")]
    public int lightningBoltDamage = 1;
    [Tooltip("Damage of each Frost Shatter hit (0.5 = two hits take one health point).")]
    public float frostShatterDamage = 0.5f;
    [Tooltip("Root Crush holds an enemy still and does no damage.")]
    public float rootCrushDamage = 0f;

    static SpellSettings loadedSettings;

    // The Spell Settings file (or these numbers, if the file is missing).
    public static SpellSettings Current
    {
        get
        {
            if (loadedSettings == null)
            {
                loadedSettings = Resources.Load<SpellSettings>("Settings/Spell Settings");
                if (loadedSettings == null)
                {
                    Debug.LogWarning("Spell Settings file not found in Assets/Resources/Settings, using the numbers in SpellSettings.cs.");
                    loadedSettings = CreateInstance<SpellSettings>();
                }
            }
            return loadedSettings;
        }
    }
}
