using UnityEngine;

// The picture of the castle behind the dragon fight. It shows the night picture while the dragon lives;
// once the dragon is beaten (CastleLight.BrightenAll) it slowly fades over to the daytime picture.
public class CastleBackdrop : MonoBehaviour
{
    public Sprite nightPicture;
    public Sprite dayPicture;
    public float fadeSeconds = 4f;
    [Tooltip("The x spot where the picture sits when the camera is right on it.")]
    public float centerX = 222f;
    [Tooltip("How much the picture follows the camera sideways. 1 = glued to the camera, 0 = stays put.")]
    public float followAmount = 0.85f;
    [Tooltip("Camera zoom while the castle picture is showing (0 = leave the camera alone).")]
    public float cameraSize = 2.6f;

    SpriteRenderer nightRenderer;
    SpriteRenderer dayRenderer;
    float dayAmount;

    void Start()
    {
        nightRenderer = GetComponent<SpriteRenderer>();
        nightRenderer.sprite = nightPicture;
        GameObject dayObject = new GameObject("Day Picture");
        dayObject.transform.SetParent(transform, false);
        dayRenderer = dayObject.AddComponent<SpriteRenderer>();
        dayRenderer.sprite = dayPicture;
        dayRenderer.sortingLayerID = nightRenderer.sortingLayerID;
        dayRenderer.sortingOrder = nightRenderer.sortingOrder + 1;
        dayRenderer.color = new Color(1f, 1f, 1f, 0f);
    }

    void Update()
    {
        if (CastleLight.LightsBright && dayAmount < 1f)
        {
            dayAmount = Mathf.MoveTowards(dayAmount, 1f, Time.deltaTime / Mathf.Max(0.01f, fadeSeconds));
            dayRenderer.color = new Color(1f, 1f, 1f, dayAmount);
        }
    }

    void LateUpdate()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            return;
        }
        float cameraX = mainCamera.transform.position.x;
        Vector3 pictureSpot = transform.position;
        pictureSpot.x = centerX + (cameraX - centerX) * followAmount;
        transform.position = pictureSpot;
        if (cameraSize > 0f)
        {
            mainCamera.orthographicSize = Mathf.MoveTowards(mainCamera.orthographicSize, cameraSize, Time.deltaTime * 2f);
        }
    }
}
