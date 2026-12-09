using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class BallBehav : MonoBehaviour
{
    [SerializeField, Min(0f)]
    private float ballHitImpulse = 4f;

    private int hitImpulseOverrideCount;
    private float hitImpulseBeforeOverride;

    [SerializeField] private CameraShake shakeCamera;

    private Rigidbody body;
    private Vector3 startingPosition;
    private Quaternion startingRotation;
    private bool resetRequested;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        startingPosition = body.position;
        startingRotation = body.rotation;
    }

    private void Update()
    {
        if (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame)
            RequestReset();
    }

    public void RequestReset()
    {
        resetRequested = true;
    }

    public void BeginHitImpulseOverride(float impulse)
    {
        if (hitImpulseOverrideCount == 0)
            hitImpulseBeforeOverride = ballHitImpulse;

        hitImpulseOverrideCount++;
        ballHitImpulse = Mathf.Max(0f, impulse);
    }

    public void EndHitImpulseOverride()
    {
        if (hitImpulseOverrideCount <= 0)
            return;

        hitImpulseOverrideCount--;
        if (hitImpulseOverrideCount == 0)
            ballHitImpulse = hitImpulseBeforeOverride;
    }

    private void FixedUpdate()
    {
        if (!resetRequested)
            return;

        resetRequested = false;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.position = startingPosition;
        body.rotation = startingRotation;
        body.WakeUp();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (body.isKinematic || collision.contactCount == 0 || collision.rigidbody == null)
            return;

        S_PlayerControl player = collision.rigidbody.GetComponent<S_PlayerControl>();
        if (player == null)
            return;

        if (player.IsSpinning)
        {
            ContactPoint contact = collision.GetContact(0);
            body.AddForceAtPosition(contact.normal * ballHitImpulse, contact.point, ForceMode.Impulse);
        }
        shakeCamera.Shake();
    }
}