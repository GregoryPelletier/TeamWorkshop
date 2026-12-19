using UnityEngine;

// Where a character's feet really are: the lowest drawn pixel of its picture (sprite pictures often have
// empty see-through space under the feet) or the bottom of its 3D model.
public static class FeetFinder
{
    // The lowest point that is actually drawn, in world units. False if nothing is drawn.
    public static bool FindFeet(GameObject character, out float feetHeight, out float feetX)
    {
        feetHeight = float.MaxValue;
        feetX = character.transform.position.x;
        bool foundAny = false;
        foreach (Renderer onePart in character.GetComponentsInChildren<Renderer>())
        {
            if (!onePart.enabled || !onePart.gameObject.activeInHierarchy || onePart.name == "Shield Bubble")
            {
                continue;
            }
            float partBottom;
            SpriteRenderer spritePart = onePart as SpriteRenderer;
            if (spritePart != null)
            {
                if (spritePart.sprite == null || !LowestPixel(spritePart, out partBottom))
                {
                    continue;
                }
            }
            else if (onePart is SkinnedMeshRenderer || onePart is MeshRenderer)
            {
                partBottom = onePart.bounds.min.y;
            }
            else
            {
                continue;
            }
            if (partBottom < feetHeight)
            {
                feetHeight = partBottom;
                feetX = onePart.bounds.center.x;
            }
            foundAny = true;
        }
        return foundAny;
    }

    // The lowest point of the sprite's outline (sprites are cut to their drawn shape, so this skips empty space).
    static bool LowestPixel(SpriteRenderer spritePart, out float lowestHeight)
    {
        lowestHeight = float.MaxValue;
        Vector2[] outlinePoints = spritePart.sprite.vertices;
        if (outlinePoints == null || outlinePoints.Length == 0)
        {
            return false;
        }
        Transform partTransform = spritePart.transform;
        foreach (Vector2 outlinePoint in outlinePoints)
        {
            Vector2 flippedPoint = new Vector2(spritePart.flipX ? -outlinePoint.x : outlinePoint.x, spritePart.flipY ? -outlinePoint.y : outlinePoint.y);
            float pointHeight = partTransform.TransformPoint(flippedPoint).y;
            if (pointHeight < lowestHeight)
            {
                lowestHeight = pointHeight;
            }
        }
        return true;
    }
}
