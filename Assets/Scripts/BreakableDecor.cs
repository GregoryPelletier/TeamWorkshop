using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

// Barrels, boxes and crates placed as decoration can be smashed like the jars: hit one with the staff
// or a spell and it breaks into pieces and drops a mana crystal (see BreakableProp).
// It finds them by name when a level loads, so nothing has to be changed in the levels.
// Props the player stands on (with a solid collider) and background pictures are left alone.
public static class BreakableDecor
{
    static readonly Regex propName = new Regex(@"^(barrel|box|crate|keg)\s*\d*$", RegexOptions.IgnoreCase);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Setup()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        SceneManager.sceneLoaded += WhenSceneLoaded;
        MakeBreakable();
    }

    static void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        MakeBreakable();
    }

    static void MakeBreakable()
    {
        SpriteRenderer[] allPictures = Object.FindObjectsByType<SpriteRenderer>();
        foreach (SpriteRenderer onePicture in allPictures)
        {
            if (!LooksBreakable(onePicture))
            {
                continue;
            }
            GameObject propObject = onePicture.gameObject;
            // switched off while the parts go on, so Health starts with the right numbers
            propObject.SetActive(false);
            Health propHealth = propObject.AddComponent<Health>();
            propHealth.team = Team.Neutral;
            propHealth.maxHealth = 1;
            propObject.AddComponent<BreakableProp>();
            propObject.SetActive(true);
        }
    }

    static bool LooksBreakable(SpriteRenderer onePicture)
    {
        if (onePicture.sprite == null)
        {
            return false;
        }
        GameObject propObject = onePicture.gameObject;
        bool nameMatches = propName.IsMatch(propObject.name.Trim()) || propName.IsMatch(onePicture.sprite.name.Trim());
        if (!nameMatches)
        {
            return false;
        }
        if (propObject.GetComponentInParent<Health>() != null)
        {
            return false;   // already breakable, or part of a creature
        }
        if (SortingLayer.IDToName(onePicture.sortingLayerID) == "Paralax")
        {
            return false;   // far-away background picture
        }
        foreach (Collider2D oneCollider in propObject.GetComponents<Collider2D>())
        {
            if (!oneCollider.isTrigger)
            {
                return false;   // the player can stand on it
            }
        }
        return true;
    }
}
