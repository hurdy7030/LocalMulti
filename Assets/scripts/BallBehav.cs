using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class BallBehav : MonoBehaviour
{
    [SerializeField, Min(0f)]
    private float ballHitImpulse = 4f;

    [SerializeField] private CameraShake shakeCamera;

    [SerializeField, Min(0f)]
    private float upwardHitImpulse = 1.5f;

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

        if (collision.rigidbody.GetComponent<S_PlayerControl>() == null)
            return;

        ContactPoint contact = collision.GetContact(0);
        // Preserve the contact-direction strike and add a world-up impulse for lift.
        body.AddForceAtPosition(contact.normal * ballHitImpulse, contact.point, ForceMode.Impulse);
        body.AddForce(Vector3.up * upwardHitImpulse, ForceMode.Impulse);
        shakeCamera.Shake();
    }
}