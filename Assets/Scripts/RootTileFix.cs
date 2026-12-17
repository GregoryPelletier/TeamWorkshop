using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// The tree-root tiles at the foot of the dirt blocks (Jungle_Tileset_38 and Jungle_Tileset_47, and their
// Scorched and Stone copies on Levels 2 and 3) are only decoration, but their collision shapes cover most of
// the tile square. The mage could stand on them in mid air beside a block, about half its height up.
// When a level loads, this takes the collision off those root tiles, so the mage walks past them
// and only the block itself is solid. Works on every level by itself, nothing has to be added to the scenes.
public class RootTileFix : MonoBehaviour
{
    static readonly string[] rootTileNames = { "Jungle_Tileset_38", "Jungle_Tileset_47" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartWatching()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        SceneManager.sceneLoaded += WhenSceneLoaded;
        FixRootsIn(SceneManager.GetActiveScene());
    }

    static void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        FixRootsIn(loadedScene);
    }

    static void FixRootsIn(Scene loadedScene)
    {
        int fixedCount = 0;
        foreach (TilemapCollider2D mapCollider in FindObjectsByType<TilemapCollider2D>(FindObjectsSortMode.None))
        {
            if (mapCollider.gameObject.scene != loadedScene)
            {
                continue;
            }
            Tilemap groundMap = mapCollider.GetComponent<Tilemap>();
            if (groundMap == null)
            {
                continue;
            }
            foreach (Vector3Int cellSpot in groundMap.cellBounds.allPositionsWithin)
            {
                TileBase cellTile = groundMap.GetTile(cellSpot);
                if (cellTile == null || !IsRootTile(cellTile.name))
                {
                    continue;
                }
                if (groundMap.GetColliderType(cellSpot) != Tile.ColliderType.None)
                {
                    groundMap.SetColliderType(cellSpot, Tile.ColliderType.None);
                    fixedCount = fixedCount + 1;
                }
            }
        }
        if (fixedCount > 0)
        {
            Debug.Log("Root Tile Fix: took the collision off " + fixedCount + " tree-root tiles in " + loadedScene.name + ".");
        }
    }

    // Jungle_Tileset_38, Jungle_Tileset_38_Scorched and Jungle_Tileset_38_Stone are all the same root (47 too).
    static bool IsRootTile(string tileName)
    {
        foreach (string rootName in rootTileNames)
        {
            if (tileName == rootName || tileName.StartsWith(rootName + "_"))
            {
                return true;
            }
        }
        return false;
    }
}
