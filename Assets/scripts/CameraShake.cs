using System.Collections;
using UnityEngine;

public class CameraShake : MonoBehaviour
{
    public bool start = false;
    public float duration = 1f;
    [Min(0f)] public float cooldown = 1f;
    public AnimationCurve curve;
    public Vector3 ShakeOffset { get; private set; }

    private CameraFollow cameraFollow;
    private bool isShaking;
    private float nextShakeTime;
    private Vector3 appliedOffset;

    private void Awake()
    {
        cameraFollow = GetComponent<CameraFollow>();
    }

    public void Shake()
    {
        if (!isActiveAndEnabled || isShaking || Time.time < nextShakeTime)
            return;
        isShaking = true;
        SetOffset(Vector3.zero);
        StartCoroutine(Shaking());
    }

    private void Update()
    {
        if (start)
        {
            start = false;
            Shake();
        }
    }

    private void SetOffset(Vector3 offset)
    {
        ShakeOffset = offset;
        // CameraFollow composes follow + shake in LateUpdate.
        // Retain standalone shake behavior when no active follow component exists.
        if (cameraFollow != null && cameraFollow.isActiveAndEnabled)
        {
            appliedOffset = Vector3.zero;
            return;
        }
        transform.position += offset - appliedOffset;
        appliedOffset = offset;
    }

    private IEnumerator Shaking()
    {
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float strength = curve != null ? curve.Evaluate(elapsedTime / duration) : 0f;
            SetOffset(Random.insideUnitSphere * strength);
            yield return null;
        }
        SetOffset(Vector3.zero);
        isShaking = false;
        nextShakeTime = Time.time + Mathf.Max(0f, cooldown);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        isShaking = false;
        nextShakeTime = Time.time + Mathf.Max(0f, cooldown);
        SetOffset(Vector3.zero);
    }
}