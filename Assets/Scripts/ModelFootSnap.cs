using UnityEngine;

// Moves a 3D model up or down once, shortly after the game starts, so the lowest point of its
// animated pose touches the ground. Some models (like the demon dragon) hover in their idle pose,
// so their resting shape in the editor is not where their feet end up while playing.
public class ModelFootSnap : MonoBehaviour
{
    [Tooltip("World height of the ground under the model.")]
    public float groundHeight = 0f;
    [Tooltip("Seconds to wait so the animation has posed the model first.")]
    public float waitSeconds = 0.25f;

    float startTime;
    bool snapDone;
    [HideInInspector] public string snapReport = "not yet";

    void Start()
    {
        startTime = Time.time;
    }

    void LateUpdate()
    {
        if (snapDone || Time.time < startTime + waitSeconds)
        {
            return;
        }
        snapDone = true;
        Renderer[] modelParts = GetComponentsInChildren<Renderer>();
        if (modelParts.Length == 0)
        {
            return;
        }
        float lowestPoint = modelParts[0].bounds.min.y;
        foreach (Renderer onePart in modelParts)
        {
            lowestPoint = Mathf.Min(lowestPoint, onePart.bounds.min.y);
        }
        float rootHeight = transform.parent != null ? transform.parent.position.y : transform.position.y;
        // only fix it while standing on the ground (not in the middle of a flight)
        snapReport = "lowest " + lowestPoint + " root " + rootHeight + " ground " + groundHeight;
        if (Mathf.Abs(rootHeight - groundHeight) < 0.6f)
        {
            transform.position += new Vector3(0f, groundHeight - lowestPoint, 0f);
            snapReport += " moved";
        }
    }
}
