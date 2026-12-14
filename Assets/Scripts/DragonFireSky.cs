using System.Collections.Generic;
using UnityEngine;

// Out past the castle windows, the dragon is flying and breathing fire.
// Every few seconds a long jet of flame sweeps across the night sky behind the hall's arches,
// and every stained glass window (WindowGlow) flashes orange for a moment.
// Put it on one object in the castle. It draws the flames between the sky and the wall pictures.
public class DragonFireSky : MonoBehaviour
{
    public Sprite[] flameFrames = new Sprite[0];
    public float shortestGap = 3f;
    public float longestGap = 6.5f;
    [Tooltip("How long one sweep takes to cross the screen.")]
    public float sweepSeconds = 2.2f;
    [Tooltip("Flames in one jet of fire.")]
    public int flamesPerJet = 14;
    public float flameSize = 1.6f;
    [Tooltip("Height of the jet above the camera's middle (a range, picked at random).")]
    public Vector2 heightRange = new Vector2(0.8f, 2.6f);
    public string sortingLayer = "Paralax";
    public int sortingOrder = -1;
    [Tooltip("Stops the fire once the player is past this x (out of the hall).")]
    public float stopX = 82f;
    [Header("Sky Fire Audio")]
    [SerializeField] private AudioSource skyAudioSource;
    [SerializeField] private AudioClip flybyFireClip;
    [SerializeField, Range(0f, 1f)] private float flybyVolume = 0.5f;
    Camera mainCamera;
    float nextJetTime;

    class FlyingFlame
    {
        public SpriteRenderer flameRenderer;
        public float startTime;
        public float startX;
        public float endX;
        public float flameHeight;
        public float frameOffset;
    }

    readonly List<FlyingFlame> flyingFlames = new List<FlyingFlame>();

    void Start()
    {
        mainCamera = Camera.main;
        nextJetTime = Time.time + 2f;
    }

    void Update()
    {
        if (mainCamera == null || flameFrames.Length == 0)
        {
            return;
        }
        bool insideHall = mainCamera.transform.position.x < stopX && !CastleLight.LightsBright;
        if (insideHall && Time.time >= nextJetTime)
        {
            StartJet();
            nextJetTime = Time.time + Random.Range(shortestGap, longestGap);
        }
        MoveFlames();
    }

    public void StartJet()
    {
        float halfWidth = mainCamera.orthographicSize * mainCamera.aspect;
        float cameraX = mainCamera.transform.position.x;
        bool goingLeft = Random.value < 0.5f;
        float fromX = goingLeft ? cameraX + halfWidth + 3f : cameraX - halfWidth - 3f;
        float toX = goingLeft ? cameraX - halfWidth - 6f : cameraX + halfWidth + 6f;
        float jetHeight = mainCamera.transform.position.y + Random.Range(heightRange.x, heightRange.y);
        for (int flameIndex = 0; flameIndex < flamesPerJet; flameIndex++)
        {
            GameObject flameObject = new GameObject("Dragon Fire");
            flameObject.transform.SetParent(transform, false);
            SpriteRenderer flameRenderer = flameObject.AddComponent<SpriteRenderer>();
            flameRenderer.sprite = flameFrames[0];
            flameRenderer.sortingLayerName = sortingLayer;
            flameRenderer.sortingOrder = sortingOrder;
            flameRenderer.flipX = !goingLeft;
            float sizeShare = 1f - flameIndex / (float)flamesPerJet * 0.6f;
            flameObject.transform.localScale = Vector3.one * flameSize * sizeShare;
            FlyingFlame oneFlame = new FlyingFlame();
            oneFlame.flameRenderer = flameRenderer;
            oneFlame.startTime = Time.time + flameIndex * 0.06f;
            oneFlame.startX = fromX;
            oneFlame.endX = toX;
            oneFlame.flameHeight = jetHeight + Random.Range(-0.15f, 0.15f) - flameIndex * 0.03f;
            oneFlame.frameOffset = Random.Range(0f, 1f);
            flameObject.transform.position = new Vector3(fromX, oneFlame.flameHeight, 0f);
            flyingFlames.Add(oneFlame);
        }
        WindowGlow.FlashAll();
        if (skyAudioSource != null && flybyFireClip != null)
        {
            skyAudioSource.pitch = Random.Range(0.92f, 1.08f);
            skyAudioSource.PlayOneShot(flybyFireClip, flybyVolume);
        }
    }

    void MoveFlames()
    {
        for (int flameIndex = flyingFlames.Count - 1; flameIndex >= 0; flameIndex--)
        {
            FlyingFlame oneFlame = flyingFlames[flameIndex];
            float flightShare = (Time.time - oneFlame.startTime) / sweepSeconds;
            if (flightShare >= 1f)
            {
                Destroy(oneFlame.flameRenderer.gameObject);
                flyingFlames.RemoveAt(flameIndex);
                continue;
            }
            float shownShare = Mathf.Clamp01(flightShare);
            float flameX = Mathf.Lerp(oneFlame.startX, oneFlame.endX, shownShare);
            oneFlame.flameRenderer.transform.position = new Vector3(flameX, oneFlame.flameHeight, 0f);
            int frameIndex = Mathf.FloorToInt((Time.time + oneFlame.frameOffset) * 14f) % flameFrames.Length;
            oneFlame.flameRenderer.sprite = flameFrames[frameIndex];
            Color flameColor = Color.white;
            flameColor.a = flightShare < 0f ? 0f : Mathf.Sin(shownShare * Mathf.PI);
            oneFlame.flameRenderer.color = flameColor;
        }
    }
}
