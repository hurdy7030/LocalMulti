using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class S_Fx : MonoBehaviour
{
    [SerializeField] private Transform frontFx;
    [SerializeField] private float forwardOffset = 0.6f;
    [SerializeField, Min(0f)] private float speedThreshold = 5f;
    [SerializeField, Min(0f)] private float sizeMultiplier = 2f;

    private Rigidbody body;
    private Vector3 initialFxScale;
    private Vector3 lastDirection = Vector3.forward;
    private bool hiddenUntilPlayerHit;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        if (frontFx != null)
            initialFxScale = frontFx.localScale;
        Hide();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isActiveAndEnabled)
            return;

        Rigidbody otherBody = collision.rigidbody;
        if (otherBody == null)
        {
            hiddenUntilPlayerHit = true;
            Hide();
        }
        else if (otherBody.GetComponent<S_PlayerControl>() != null)
        {
            hiddenUntilPlayerHit = false;
        }
    }

    private void LateUpdate()
    {
        if (frontFx == null)
            return;

        Vector3 velocity = body.linearVelocity;
        float threshold = Mathf.Max(0f, speedThreshold);
        if (hiddenUntilPlayerHit || velocity.sqrMagnitude < threshold * threshold)
        {
            Hide();
            return;
        }

        if (velocity.sqrMagnitude > 0.0001f)
            lastDirection = velocity.normalized;

        // Align the opposite end of FrontFx with flight velocity; keep its position ahead of the ball.
        frontFx.position = transform.position + lastDirection * forwardOffset;
        frontFx.rotation = Quaternion.FromToRotation(Vector3.down, lastDirection);
        frontFx.localScale = initialFxScale * sizeMultiplier;
        frontFx.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        Hide();
    }

    private void Hide()
    {
        if (frontFx != null)
            frontFx.gameObject.SetActive(false);
    }
}