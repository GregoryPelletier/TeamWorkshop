using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothSpeed = 5f;
    // Maintains the -10 Z position so the camera stays in front of the 2D scene, 
    // and adds a slight 1 unit vertical lift so it isn't staring exactly at the player's feet.
    public Vector3 offset = new Vector3(0f, 1f, -10f);

    [Tooltip("Untick to keep the camera at one height (Fixed Height) instead of following the player up and down.")]
    public bool followHeight = true;
    public float fixedHeight = 2.45f;

    [Header("Rule of thirds")]
    [Tooltip("How far the camera looks ahead of the mage, as a share of half the screen's width. 0.33 puts the mage on the third line, so more of the level ahead is in view.")]
    [Range(0f, 0.6f)]
    public float lookAheadShare = 0.33f;
    [Tooltip("How quickly the view swings over when the mage turns around (half screen widths per second).")]
    public float lookAheadSpeed = 1.2f;

    [Header("Background Bounds")]
    [Tooltip("Optional: drag your stationary background SpriteRenderer here to keep the camera inside it.")]
    public SpriteRenderer backgroundSprite;
    [Tooltip("Optional: or drag a BoxCollider2D (set to Is Trigger) framing your level/background here. Overrides Background Sprite if both are set.")]
    public Collider2D boundsCollider;

    float lookAhead;
    Camera myCamera;

    void LateUpdate()
    {
        if (target != null)
        {
            Vector3 desiredPosition = GetClampedTargetPosition();
            Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
            transform.position = ClampToBounds(smoothedPosition);
        }
    }

    // Call this when teleporting the player to a new room/arena so the camera clamps to the new area.
    public void SetBoundsCollider(Collider2D newBounds, bool snapImmediately = true)
    {
        boundsCollider = newBounds;
        if (snapImmediately && target != null)
        {
            lookAhead = 0f;
            transform.position = GetClampedTargetPosition();
        }
    }

    Vector3 GetClampedTargetPosition()
    {
        Vector3 desiredPosition = target.position + offset;

        if (myCamera == null)
        {
            myCamera = GetComponent<Camera>();
        }

        if (myCamera != null && myCamera.orthographic)
        {
            float halfWidth = myCamera.orthographicSize * myCamera.aspect;
            float facingSide = target.lossyScale.x < 0f ? -1f : 1f;
            float wantedAhead = facingSide * halfWidth * lookAheadShare;
            lookAhead = Mathf.MoveTowards(lookAhead, wantedAhead, lookAheadSpeed * halfWidth * Time.deltaTime);
            desiredPosition.x += lookAhead;
        }

        if (!followHeight)
        {
            desiredPosition.y = fixedHeight;
        }

        return ClampToBounds(desiredPosition);
    }

    Vector3 ClampToBounds(Vector3 pos)
    {
        if (myCamera == null)
        {
            myCamera = GetComponent<Camera>();
        }

        if (myCamera != null && myCamera.orthographic && TryGetBackgroundBounds(out Bounds bgBounds))
        {
            float halfHeight = myCamera.orthographicSize;
            float halfWidth = halfHeight * myCamera.aspect;

            float minX = bgBounds.min.x + halfWidth;
            float maxX = bgBounds.max.x - halfWidth;
            float minY = bgBounds.min.y + halfHeight;
            float maxY = bgBounds.max.y - halfHeight;

            pos.x = (minX > maxX) ? bgBounds.center.x : Mathf.Clamp(pos.x, minX, maxX);
            pos.y = (minY > maxY) ? bgBounds.center.y : Mathf.Clamp(pos.y, minY, maxY);

            // the mage always stays on screen, even if he is outside the area the camera is kept in
            if (target != null)
            {
                float sideRoom = Mathf.Max(0.2f, halfWidth - 1f);
                float upRoom = Mathf.Max(0.2f, halfHeight - 0.8f);
                pos.x = Mathf.Clamp(pos.x, target.position.x - sideRoom, target.position.x + sideRoom);
                pos.y = Mathf.Clamp(pos.y, target.position.y - upRoom + 0.5f, target.position.y + upRoom);
            }
        }

        pos.z = offset.z;
        return pos;
    }

    bool TryGetBackgroundBounds(out Bounds bounds)
    {
        if (boundsCollider != null)
        {
            bounds = boundsCollider.bounds;
            return true;
        }
        if (backgroundSprite != null)
        {
            bounds = backgroundSprite.bounds;
            return true;
        }
        bounds = default;
        return false;
    }
}