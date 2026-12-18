using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// In the castle, a block whose side drops more than the mage can jump back up (2 units or more) is a spot
// you can only go one way: once you jump down, you cannot get back. When the castle loads, this adds a small
// step (half the drop, one unit high, two tiles wide) at the foot of every such drop, made from the block's
// own tiles, so the mage can always climb back. Nothing has to be added to the scene.
public class StepUpFix : MonoBehaviour
{
    const int tooTallCells = 4;     // 4 tiles of half a unit = 2 units: taller than the mage can jump
    const int stepCells = 2;        // the step is 1 unit high
    const int stepWidth = 2;        // and 1 unit wide

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartWatching()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        SceneManager.sceneLoaded += WhenSceneLoaded;
        AddStepsIn(SceneManager.GetActiveScene());
    }

    static void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        AddStepsIn(loadedScene);
    }

    static void AddStepsIn(Scene loadedScene)
    {
        if (!loadedScene.name.ToLower().Contains("castle"))
        {
            return;
        }
        int stepCount = 0;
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
            stepCount += AddStepsTo(groundMap);
        }
        if (stepCount > 0)
        {
            Debug.Log("Step Up Fix: added " + stepCount + " step(s) in " + loadedScene.name + " so no drop is too tall to climb back up.");
        }
    }

    static int AddStepsTo(Tilemap groundMap)
    {
        groundMap.CompressBounds();
        BoundsInt mapBounds = groundMap.cellBounds;
        int columnCount = mapBounds.size.x;
        int[] topCell = new int[columnCount];
        for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
        {
            topCell[columnIndex] = TopOf(groundMap, mapBounds.xMin + columnIndex, mapBounds);
        }
        int stepCount = 0;
        for (int columnIndex = 1; columnIndex < columnCount; columnIndex++)
        {
            int leftTop = topCell[columnIndex - 1];
            int rightTop = topCell[columnIndex];
            if (leftTop == int.MinValue || rightTop == int.MinValue || Mathf.Abs(leftTop - rightTop) < tooTallCells)
            {
                continue;
            }
            // the step goes on the low side, against the block
            bool lowOnRight = rightTop < leftTop;
            int lowTop = lowOnRight ? rightTop : leftTop;
            int highColumn = mapBounds.xMin + (lowOnRight ? columnIndex - 1 : columnIndex);
            int firstColumn = mapBounds.xMin + (lowOnRight ? columnIndex : columnIndex - 1);
            int stepDirection = lowOnRight ? 1 : -1;
            // tiles from inside the block (not its corner, whose shape is cut), so the step is solid all the way across
            int highTop = lowOnRight ? leftTop : rightTop;
            int insideColumn = highColumn - stepDirection;
            TileBase topTile = groundMap.GetTile(new Vector3Int(insideColumn, highTop, 0));
            TileBase fillTile = groundMap.GetTile(new Vector3Int(insideColumn, highTop - 1, 0));
            if (topTile == null)
            {
                topTile = groundMap.GetTile(new Vector3Int(highColumn, highTop, 0));
            }
            if (fillTile == null)
            {
                fillTile = topTile;
            }
            if (topTile == null || !StepFits(groundMap, firstColumn, stepDirection, lowTop))
            {
                continue;
            }
            for (int widthIndex = 0; widthIndex < stepWidth; widthIndex++)
            {
                for (int heightIndex = 1; heightIndex <= stepCells; heightIndex++)
                {
                    TileBase pickedTile = heightIndex == stepCells ? topTile : fillTile;
                    Vector3Int stepCell = new Vector3Int(firstColumn + widthIndex * stepDirection, lowTop + heightIndex, 0);
                    groundMap.SetTile(stepCell, pickedTile);
                    if (heightIndex < stepCells)
                    {
                        groundMap.SetColliderType(stepCell, Tile.ColliderType.Grid);   // the lower row is a full square, so there is no gap under the top
                    }
                }
            }
            stepCount++;
        }
        return stepCount;
    }

    // The highest solid tile in this column (int.MinValue if the column is empty).
    static int TopOf(Tilemap groundMap, int columnX, BoundsInt mapBounds)
    {
        for (int cellY = mapBounds.yMax - 1; cellY >= mapBounds.yMin; cellY--)
        {
            Vector3Int cellSpot = new Vector3Int(columnX, cellY, 0);
            if (groundMap.GetTile(cellSpot) != null && groundMap.GetColliderType(cellSpot) != Tile.ColliderType.None)
            {
                return cellY;
            }
        }
        return int.MinValue;
    }

    // The step's cells, and three cells of head room above it, must all be empty.
    static bool StepFits(Tilemap groundMap, int firstColumn, int stepDirection, int lowTop)
    {
        for (int widthIndex = 0; widthIndex < stepWidth; widthIndex++)
        {
            for (int heightIndex = 1; heightIndex <= stepCells + 3; heightIndex++)
            {
                if (groundMap.GetTile(new Vector3Int(firstColumn + widthIndex * stepDirection, lowTop + heightIndex, 0)) != null)
                {
                    return false;
                }
            }
        }
        return true;
    }
}
