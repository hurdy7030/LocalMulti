using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(0f)] private float followRatio = 0.05f;
    [SerializeField, Min(0f)] private float maxOffset = 0.5f;
    [SerializeField, Min(0.01f)] private float smoothTime = 0.3f;

    private Vector3 initialPosition;
    private float initialTargetX;
    private float offset;
    private float velocity;
    private CameraShake cameraShake;

    private void Awake()
    {
        initialPosition = transform.position;
        initialTargetX = target != null ? target.position.x : 0f;
        cameraShake = GetComponent<CameraShake>();
    }

    public void SetBasePosition(Vector3 position)
    {
        initialPosition = position;
    }

    private void LateUpdate()
    {
        float desiredOffset = target != null
            ? Mathf.Clamp((target.position.x - initialTargetX) * followRatio, -maxOffset, maxOffset)
            : 0f;
        offset = Mathf.SmoothDamp(offset, desiredOffset, ref velocity, smoothTime);

        Vector3 position = initialPosition + Vector3.right * offset;
        if (cameraShake != null && cameraShake.isActiveAndEnabled)
            position += cameraShake.ShakeOffset;
        transform.position = position;
    }
}