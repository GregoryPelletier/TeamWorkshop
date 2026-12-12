using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// The background (wall torches and other small pictures) slides a little as the camera moves (parallax),
// so a torch on a back wall can end up looking stuck in the middle of a staircase or a stone block.
// This hides any small background picture while it overlaps solid ground, and shows it again once it is clear.
public class HideDecorInWalls : MonoBehaviour
{
    const float CheckEvery = 0.1f;
    const float BiggestSize = 1.5f;
    List<SpriteRenderer> smallPictures = new List<SpriteRenderer>();
    float nextCheck;
    int groundLayers;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void HookScenes()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        SceneManager.sceneLoaded += WhenSceneLoaded;
    }

    static void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        // only the castle has torches and windows on its back walls; the forests keep their plants as they are
        if (!loadedScene.name.ToLower().Contains("castle") || Object.FindAnyObjectByType<ParallaxBackground>() == null)
        {
            return;
        }
        GameObject hiderObject = new GameObject("Hide Decor In Walls");
        hiderObject.AddComponent<HideDecorInWalls>();
    }

    void Start()
    {
        groundLayers = LayerMask.GetMask("Ground");
        foreach (ParallaxBackground oneLayer in FindObjectsByType<ParallaxBackground>(FindObjectsSortMode.None))
        {
            foreach (SpriteRenderer onePicture in oneLayer.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Vector3 pictureSize = onePicture.bounds.size;
                if (onePicture.sprite != null && pictureSize.x < BiggestSize && pictureSize.y < BiggestSize)
                {
                    smallPictures.Add(onePicture);
                }
            }
        }
    }

    void LateUpdate()
    {
        if (Time.time < nextCheck)
        {
            return;
        }
        nextCheck = Time.time + CheckEvery;
        foreach (SpriteRenderer onePicture in smallPictures)
        {
            if (onePicture == null)
            {
                continue;
            }
            Bounds pictureBox = onePicture.bounds;
            Vector2 lowSpot = new Vector2(pictureBox.center.x, pictureBox.min.y + pictureBox.size.y * 0.15f);
            Vector2 leftSpot = new Vector2(pictureBox.min.x + pictureBox.size.x * 0.2f, pictureBox.center.y);
            Vector2 rightSpot = new Vector2(pictureBox.max.x - pictureBox.size.x * 0.2f, pictureBox.center.y);
            bool insideWall = InsideGround(pictureBox.center) || InsideGround(lowSpot) || InsideGround(leftSpot) || InsideGround(rightSpot);
            onePicture.enabled = !insideWall;
        }
    }

    bool InsideGround(Vector2 checkSpot)
    {
        foreach (Collider2D oneCollider in Physics2D.OverlapPointAll(checkSpot, groundLayers))
        {
            if (!oneCollider.isTrigger && !oneCollider.usedByEffector)
            {
                return true;
            }
        }
        return false;
    }
}
