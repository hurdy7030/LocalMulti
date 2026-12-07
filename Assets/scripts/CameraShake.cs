using System.Collections;
using UnityEngine;

public class CameraShake : MonoBehaviour
{
    public bool start = false;
    public float duration = 1f;
    public AnimationCurve curve;
    public Vector3 ShakeOffset { get; private set; }

    private CameraFollow cameraFollow;
    private Coroutine shakingRoutine;
    private Vector3 appliedOffset;

    private void Awake()
    {
        cameraFollow = GetComponent<CameraFollow>();
    }

    public void Shake()
    {
        if (!isActiveAndEnabled)
            return;
        if (shakingRoutine != null)
            StopCoroutine(shakingRoutine);
        SetOffset(Vector3.zero);
        shakingRoutine = StartCoroutine(Shaking());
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
        shakingRoutine = null;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        shakingRoutine = null;
        SetOffset(Vector3.zero);
    }
}