using UnityEngine;
using UnityEngine.SceneManagement;

// Keeps a walking creature's feet right on the floor (a gap of 0) as it moves over uneven ground,
// steps and slopes. Walkers only slide sideways, so without this they kept the height they started at
// and walked on air over low spots. When the level starts it notes how its feet sit on the floor
// where it was placed, then keeps them sitting exactly that way wherever it walks.
// Hops and leaps move the creature up and down themselves: while something else is changing
// its height, this waits and lets the move finish.
// It is added by itself to every creature that walks (not flyers, not the dragon, not the mage).
public class StandOnFloor : MonoBehaviour
{
    const float reachDown = 1.2f;    // follows the floor down a step this tall
    const float reachUp = 0.8f;      // and up a step this tall
    const float snapSpeed = 10f;     // units per second it slides onto the floor

    Health myHealth;
    float rootAboveFloor;            // how far its position is above the floor when its feet are on it
    bool floorKnown;
    bool feetMeasured;
    float startTime;
    float heightISet = float.NaN;

    // What it stood on last (for the test tools).
    public string LastFloor { get; private set; }

    // How far its position is above the floor when its feet are on it.
    public float RootAboveFloor
    {
        get
        {
            return rootAboveFloor;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartWatching()
    {
        SceneManager.sceneLoaded += (loadedScene, loadMode) => AddToWalkers();
        AddToWalkers();
    }

    // Gives every walking creature in the level a StandOnFloor.
    public static void AddToWalkers()
    {
        foreach (Health oneHealth in Object.FindObjectsByType<Health>(FindObjectsInactive.Include))
        {
            if (IsWalker(oneHealth) && oneHealth.GetComponent<StandOnFloor>() == null)
            {
                oneHealth.gameObject.AddComponent<StandOnFloor>();
            }
        }
    }

    static bool IsWalker(Health oneHealth)
    {
        if (oneHealth.team == Team.Player || oneHealth.GetComponent<PlayerMovement>() != null)
        {
            return false;
        }
        if (oneHealth.GetComponent<DragonBoss>() != null || oneHealth.GetComponentInParent<DragonBoss>() != null)
        {
            return false;
        }
        ChaseAI oneChaser = oneHealth.GetComponent<ChaseAI>();
        if (oneChaser != null && oneChaser.moveStyle == ChaseAI.MoveStyle.Fly)
        {
            return false;
        }
        Rigidbody2D oneBody = oneHealth.GetComponent<Rigidbody2D>();
        if (oneBody != null && oneBody.bodyType == RigidbodyType2D.Dynamic && oneBody.gravityScale > 0f && oneBody.simulated)
        {
            return false;   // real gravity already puts it on the floor
        }
        return oneChaser != null || oneHealth.GetComponent<BossTactics>() != null || oneHealth.GetComponent<EnemyTactics>() != null;
    }

    void Start()
    {
        startTime = Time.time;
        myHealth = GetComponent<Health>();
        float floorHeight;
        if (FindFloorUnder(transform.position.y, out floorHeight))
        {
            rootAboveFloor = transform.position.y - floorHeight;
            floorKnown = rootAboveFloor > -2f && rootAboveFloor < 3f;
        }
    }

    void LateUpdate()
    {
        if (!floorKnown || (myHealth != null && myHealth.IsDefeated))
        {
            return;
        }
        if (!feetMeasured && Time.time > startTime + 0.3f)
        {
            MeasureDrawnFeet();
        }
        // someone else moved it up or down this frame (a hop, a leap, a rise): leave it alone
        if (!float.IsNaN(heightISet) && Mathf.Abs(transform.position.y - heightISet) > 0.0001f)
        {
            heightISet = float.NaN;
            return;
        }
        float floorHeight;
        if (!FindFloorUnder(transform.position.y, out floorHeight))
        {
            heightISet = transform.position.y;
            return;   // no floor close under it (it is over a gap): stay as it is
        }
        Vector3 nextSpot = transform.position;
        nextSpot.y = Mathf.MoveTowards(nextSpot.y, floorHeight + rootAboveFloor, snapSpeed * Time.deltaTime);
        transform.position = nextSpot;
        heightISet = nextSpot.y;
    }

    // A creature drawn as a flat picture: its feet are the lowest drawn pixel, which can sit a little
    // above or below where it was placed. From now on that lowest pixel is what sits on the floor (a gap of 0).
    // 3D models keep the spot they were placed at (their outline box is not exact).
    void MeasureDrawnFeet()
    {
        feetMeasured = true;
        if (GetComponentInChildren<SkinnedMeshRenderer>() != null || GetComponentInChildren<MeshRenderer>() != null)
        {
            return;
        }
        float drawnFeet;
        float feetX;
        if (!FeetFinder.FindFeet(gameObject, out drawnFeet, out feetX))
        {
            return;
        }
        float drawnRoot = transform.position.y - drawnFeet;
        if (Mathf.Abs(drawnRoot - rootAboveFloor) < 0.6f)
        {
            rootAboveFloor = drawnRoot;
        }
    }

    // The floor under the middle of its body, looking from a step above its feet to a step below.
    bool FindFloorUnder(float rootHeight, out float floorHeight)
    {
        Bounds bodyBox = myHealth != null ? myHealth.BodyBounds() : new Bounds(transform.position, Vector3.one * 0.5f);
        float feetHeight = floorKnown ? rootHeight - rootAboveFloor : bodyBox.min.y;
        bool foundFloor = FloorFinder.FindFloor(new Vector2(bodyBox.center.x, feetHeight + reachUp), reachUp + reachDown, feetHeight + 0.05f, out floorHeight);
        if (foundFloor && floorHeight > feetHeight + reachUp + 0.05f)
        {
            foundFloor = false;   // that is the top of a wall or a tall stump it is up against, not a step
        }
        LastFloor = foundFloor ? FloorFinder.LastFloorName + " at " + floorHeight.ToString("0.00") : "none";
        return foundFloor;
    }
}
