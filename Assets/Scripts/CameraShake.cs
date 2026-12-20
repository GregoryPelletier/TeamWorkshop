using UnityEngine;

// Shakes the game camera for a moment when something big happens (the mage is hit, a boss slams the ground,
// lightning strikes, a boss is beaten). Any script can call CameraShake.Shake(seconds, strength):
// seconds is how long it lasts and strength is how far the view moves (in units; 0.1 is a small bump,
// 0.3 is a big slam). It fades out smoothly, and when it ends the camera is put back exactly as it was
// (same spot the follow script wants, same rotation, same zoom).
// It adds itself to the main camera the first time it is used, so nothing needs setting up.
[DefaultExecutionOrder(1000)]   // after the camera follow script has moved the camera this frame
public class CameraShake : MonoBehaviour
{
    const float rollDegrees = 1.5f;   // the view also tips a little, this many degrees at full strength
    const float shakeSpeed = 25f;     // how fast it wobbles

    float shakeSeconds;
    float shakeStrength;
    float shakeLeft;
    float noiseSeed;
    Vector3 appliedOffset;
    Quaternion restRotation;
    bool isShaking;

    // Starts a shake on the main camera. A stronger shake replaces a weaker one; a weaker one never cuts a strong one short.
    public static void Shake(float seconds, float strength)
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null || seconds <= 0f || strength <= 0f)
        {
            return;
        }
        CameraShake cameraShake = mainCamera.GetComponent<CameraShake>();
        if (cameraShake == null)
        {
            cameraShake = mainCamera.gameObject.AddComponent<CameraShake>();
        }
        cameraShake.StartShake(seconds, strength);
    }

    void StartShake(float seconds, float strength)
    {
        float strengthNow = isShaking ? shakeStrength * (shakeLeft / shakeSeconds) : 0f;
        if (strength < strengthNow)
        {
            return;
        }
        if (!isShaking)
        {
            restRotation = transform.localRotation;
            noiseSeed = Random.Range(0f, 100f);
        }
        shakeSeconds = seconds;
        shakeLeft = seconds;
        shakeStrength = strength;
        isShaking = true;
    }

    // Before anything moves the camera this frame, take last frame's shake back off,
    // so the follow script always works from the camera's real spot.
    void Update()
    {
        RemoveShake();
    }

    void LateUpdate()
    {
        if (!isShaking)
        {
            return;
        }
        shakeLeft -= Time.unscaledDeltaTime;
        if (shakeLeft <= 0f)
        {
            StopShake();
            return;
        }
        float fadeShare = shakeLeft / shakeSeconds;   // strongest at the start, fading to nothing
        float noiseTime = Time.unscaledTime * shakeSpeed;
        float sideMove = (Mathf.PerlinNoise(noiseSeed, noiseTime) - 0.5f) * 2f;
        float upMove = (Mathf.PerlinNoise(noiseSeed + 10f, noiseTime) - 0.5f) * 2f;
        float tipMove = (Mathf.PerlinNoise(noiseSeed + 20f, noiseTime) - 0.5f) * 2f;
        appliedOffset = new Vector3(sideMove, upMove, 0f) * shakeStrength * fadeShare;
        transform.position += appliedOffset;
        transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, tipMove * rollDegrees * fadeShare * Mathf.Clamp01(shakeStrength * 4f));
    }

    void RemoveShake()
    {
        if (appliedOffset != Vector3.zero)
        {
            transform.position -= appliedOffset;
            appliedOffset = Vector3.zero;
        }
    }

    void StopShake()
    {
        RemoveShake();
        transform.localRotation = restRotation;
        isShaking = false;
    }

    void OnDisable()
    {
        if (isShaking)
        {
            StopShake();
        }
    }
}
