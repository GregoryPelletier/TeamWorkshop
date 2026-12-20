using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Makes the ground one solid block (playtest: potions fell down inside the castle floor and could not
// be reached). The castle and Level 3 ground tiles only have collision on their drawn part, which stops a
// little below the top of each tile, so a thick floor was really thin solid strips with gaps between them,
// and things that slipped in got stuck under the floor. When a level starts, every ground tile with another
// tile on top of it gets collision over its whole square, so the inside of every floor and wall is solid.
// The top tiles keep their own shape, so the floor you stand on is exactly where it is drawn.
// It works by itself on every level (nothing is added by hand).
public class SolidGround : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartWatching()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        SceneManager.sceneLoaded += WhenSceneLoaded;
        MakeRunner();
    }

    static void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        MakeRunner();
    }

    // Runs once the level has finished setting up its tiles (the one-way branches and the tree roots go first).
    static void MakeRunner()
    {
        new GameObject("Solid Ground").AddComponent<SolidGround>();
    }

    void Start()
    {
        FillAllGround();
        Destroy(gameObject);
    }

    public static void FillAllGround()
    {
        foreach (TilemapCollider2D groundCollider in Object.FindObjectsByType<TilemapCollider2D>())
        {
            Tilemap groundMap = groundCollider.GetComponent<Tilemap>();
            if (groundMap == null || groundCollider.isTrigger || groundCollider.usedByEffector)
            {
                continue;   // one-way branches stay one-way
            }
            FillGround(groundMap, groundCollider);
        }
    }

    static void FillGround(Tilemap groundMap, TilemapCollider2D groundCollider)
    {
        int filledCount = 0;
        groundMap.CompressBounds();
        foreach (Vector3Int cellSpot in groundMap.cellBounds.allPositionsWithin)
        {
            if (!groundMap.HasTile(cellSpot) || !groundMap.HasTile(cellSpot + Vector3Int.up))
            {
                continue;   // empty, or a top tile (keeps the shape of its drawing)
            }
            if (groundMap.GetColliderType(cellSpot) != Tile.ColliderType.Sprite)
            {
                continue;   // no collision on purpose, or already a full square
            }
            if (groundMap.GetColliderType(cellSpot + Vector3Int.up) == Tile.ColliderType.None)
            {
                continue;   // the tile above is only decoration: this one is really the top
            }
            groundMap.SetColliderType(cellSpot, Tile.ColliderType.Grid);
            filledCount++;
        }
        if (filledCount == 0)
        {
            return;
        }
        groundCollider.ProcessTilemapChanges();
        CompositeCollider2D groundComposite = groundCollider.GetComponent<CompositeCollider2D>();
        if (groundComposite != null)
        {
            groundComposite.GenerateGeometry();
        }
        Physics2D.SyncTransforms();
    }
}
