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

    float lookAhead;
    Camera myCamera;

    void LateUpdate()
    {
        if (target != null)
        {
            Vector3 desiredPosition = target.position + offset;
            // look ahead in the direction the mage faces (the mage flips by turning its x scale around)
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
            // Lerp smooths the transition between the current position and the target position
            transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        }
    }
}