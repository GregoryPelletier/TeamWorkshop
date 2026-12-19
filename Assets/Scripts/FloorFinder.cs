using UnityEngine;

// Finds the top of the solid floor under a spot. Used by anything that has to sit on the floor
// (potions, walking creatures, jars) so nothing ends up floating above it or sunk inside it.
// Trigger areas (camera bounds, door zones, pickups) and characters are looked through, never stood on.
// If the spot is inside the ground, it looks from just above the ground instead, so the top is still found.
public static class FloorFinder
{
    // The name of what the last FindFloor stood on (for the test tools).
    public static string LastFloorName = "";

    // The floor's top height under this spot, looking down at most maxDrop units. False if there is no floor.
    public static bool FindFloor(Vector2 fromSpot, float maxDrop, out float floorHeight)
    {
        return FindFloor(fromSpot, maxDrop, float.PositiveInfinity, out floorHeight);
    }

    // The same, but one-way branches (you can jump up through them) only count when their top is no
    // higher than oneWayBelow: a walker passing under a low branch stays on the ground instead of popping up onto it.
    public static bool FindFloor(Vector2 fromSpot, float maxDrop, float oneWayBelow, out float floorHeight)
    {
        floorHeight = fromSpot.y;
        Vector2 startSpot = fromSpot;
        float liftedBy = 0f;
        while (IsSolidAt(startSpot) && liftedBy < 6f)
        {
            startSpot.y += 0.1f;   // started inside the ground: climb out of it first
            liftedBy += 0.1f;
        }
        RaycastHit2D[] floorHits = Physics2D.RaycastAll(startSpot, Vector2.down, maxDrop + liftedBy);
        float closestDistance = float.MaxValue;
        bool foundFloor = false;
        foreach (RaycastHit2D floorHit in floorHits)
        {
            if (!IsFloorCollider(floorHit.collider) || floorHit.distance <= 0f)
            {
                continue;
            }
            if (floorHit.collider.usedByEffector && floorHit.point.y > oneWayBelow)
            {
                continue;
            }
            if (floorHit.distance < closestDistance)
            {
                closestDistance = floorHit.distance;
                floorHeight = floorHit.point.y;
                foundFloor = true;
                LastFloorName = floorHit.collider.name + (liftedBy > 0f ? " (lifted " + liftedBy.ToString("0.0") + ")" : "");
            }
        }
        return foundFloor;
    }

    // True if this spot is inside something you can stand on.
    public static bool IsSolidAt(Vector2 checkSpot)
    {
        foreach (Collider2D foundCollider in Physics2D.OverlapPointAll(checkSpot))
        {
            if (IsFloorCollider(foundCollider) && !foundCollider.usedByEffector)
            {
                return true;
            }
        }
        return false;
    }

    // Ground, walls, platforms and props: anything solid that is not a character or a trigger area.
    public static bool IsFloorCollider(Collider2D someCollider)
    {
        if (someCollider == null || someCollider.isTrigger)
        {
            return false;
        }
        return someCollider.GetComponentInParent<Health>() == null;
    }
}
