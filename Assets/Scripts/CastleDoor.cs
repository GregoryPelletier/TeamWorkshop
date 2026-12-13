using UnityEngine;

// The great door at the end of the castle hall. Walk into it once the three returning bosses are beaten:
// the screen fades to black, the player steps outside in front of the castle (Outside Spot),
// the hall's background is hidden and the outside backdrop is shown, then the screen fades back in.
// Put it on the door picture with a Box Collider 2D ticked Is Trigger.
public class CastleDoor : MonoBehaviour
{
    [Tooltip("Where the player stands once outside.")]
    public Transform outsideSpot;
    [Tooltip("Every one of these must be done before the door opens (leave empty for no lock).")]
    public SpellUpgrade[] mustBeDone = new SpellUpgrade[0];
    public string lockedMessage = "The great door is sealed. Defeat the three bosses in the hall to open it.";
    public string openMessage = "The dragon waits outside...";
    [Tooltip("Turned off when the player goes outside (the hall's background layers).")]
    public GameObject[] hideOutside = new GameObject[0];
    [Tooltip("Turned on when the player goes outside (the castle backdrop and the dragon).")]
    public GameObject[] showOutside = new GameObject[0];
    [Tooltip("BoxCollider2D (set to Is Trigger) framing the outside castle backdrop so the camera stays inside it.")]
    public Collider2D outsideCameraBounds;
    public float fadeSeconds = 0.8f;
    [Tooltip("Camera zoom outside, so the dragon and the castle fit on screen (0 = leave it as it is).")]
    public float outsideCameraSize = 2.6f;
    [Tooltip("Outside, the camera looks this far ahead of the mage (to the right) so the dragon fits on screen.")]
    public float outsideLookAhead = 1.8f;

    enum DoorStep { Waiting, FadingOut, FadingIn, Done }

    DoorStep doorStep = DoorStep.Waiting;
    float fadeAmount;
    Transform playerTransform;
    float nextMessageTime;

    void Start()
    {
        foreach (GameObject oneObject in showOutside)
        {
            if (oneObject != null)
            {
                oneObject.SetActive(false);
            }
        }
    }

    void OnTriggerEnter2D(Collider2D otherCollider)
    {
        TryOpen(otherCollider);
    }

    void OnTriggerStay2D(Collider2D otherCollider)
    {
        TryOpen(otherCollider);
    }

    void TryOpen(Collider2D otherCollider)
    {
        if (doorStep != DoorStep.Waiting)
        {
            return;
        }
        PlayerMovement playerMovement = otherCollider.GetComponentInParent<PlayerMovement>();
        if (playerMovement == null)
        {
            return;
        }
        if (!BossesBeaten())
        {
            if (Time.time >= nextMessageTime)
            {
                GameMessage.Show(lockedMessage, 3f);
                nextMessageTime = Time.time + 3f;
            }
            return;
        }
        playerTransform = playerMovement.transform;
        doorStep = DoorStep.FadingOut;
    }

    bool BossesBeaten()
    {
        foreach (SpellUpgrade oneUpgrade in mustBeDone)
        {
            if (oneUpgrade != null && !oneUpgrade.IsDone)
            {
                return false;
            }
        }
        return true;
    }

    void Update()
    {
        if (doorStep == DoorStep.FadingOut)
        {
            fadeAmount = Mathf.MoveTowards(fadeAmount, 1f, Time.deltaTime / fadeSeconds);
            if (fadeAmount >= 1f)
            {
                StepOutside();
                doorStep = DoorStep.FadingIn;
            }
        }
        else if (doorStep == DoorStep.FadingIn)
        {
            fadeAmount = Mathf.MoveTowards(fadeAmount, 0f, Time.deltaTime / fadeSeconds);
            if (fadeAmount <= 0f)
            {
                doorStep = DoorStep.Done;
            }
        }
    }

    void StepOutside()
    {
        foreach (GameObject oneObject in hideOutside)
        {
            if (oneObject != null)
            {
                oneObject.SetActive(false);
            }
        }
        foreach (GameObject oneObject in showOutside)
        {
            if (oneObject != null)
            {
                oneObject.SetActive(true);
            }
        }
        if (playerTransform != null && outsideSpot != null)
        {
            Rigidbody2D playerBody = playerTransform.GetComponent<Rigidbody2D>();
            if (playerBody != null)
            {
                playerBody.linearVelocity = Vector2.zero;
                playerBody.position = outsideSpot.position;
            }
            playerTransform.position = outsideSpot.position;
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                // Apply the new camera size FIRST so bounds clamping uses the 2.6 zoom
                if (outsideCameraSize > 0f)
                {
                    mainCamera.orthographicSize = outsideCameraSize;
                }

                CameraFollow cameraFollow = mainCamera.GetComponent<CameraFollow>();
                if (cameraFollow != null)
                {
                    cameraFollow.offset = new Vector3(outsideLookAhead, cameraFollow.offset.y, cameraFollow.offset.z);
                    if (outsideCameraBounds != null)
                    {
                        cameraFollow.SetBoundsCollider(outsideCameraBounds, snapImmediately: true);
                    }
                    else
                    {
                        mainCamera.transform.position = outsideSpot.position + cameraFollow.offset;
                    }
                }
                else
                {
                    mainCamera.transform.position = outsideSpot.position + new Vector3(0f, 1f, -10f);
                }
            }
        }
        GameMessage.Show(openMessage, 4f);
    }

    void OnGUI()
    {
        if (fadeAmount <= 0f)
        {
            return;
        }
        Color oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, fadeAmount);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = oldColor;
    }
}