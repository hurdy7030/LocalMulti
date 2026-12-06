using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(S_GamepadAssign))]
[RequireComponent(typeof(Rigidbody))]
public class S_PlayerControl : MonoBehaviour
{
    [SerializeField, Min(0f)]
    private float jumpImpulse = 8f;

    [SerializeField]
    private Transform groundPoint;

    [SerializeField, Range(0f, 80f)]
    private float maxTiltAngle = 30f;

    [SerializeField, Range(0f, 0.4f)]
    private float stickDeadzone = 0.12f;

    private S_GamepadAssign gamepadAssign;
    private Rigidbody body;
    private Quaternion uprightRotation;
    private Vector2 stick;
    private bool jumpRequested;
    private bool canJump = true;
    private bool grounded;

    private void Awake()
    {
        gamepadAssign = GetComponent<S_GamepadAssign>();
        body = GetComponent<Rigidbody>();
        uprightRotation = transform.rotation;

        if (groundPoint == null)
        {
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child != transform && child.name == "GroundPoint")
                {
                    groundPoint = child;
                    break;
                }
            }
        }
    }

    private void Update()
    {
        Gamepad gamepad = gamepadAssign.GetAssignedGamepad();
        if (gamepad == null)
        {
            stick = Vector2.zero;
            return;
        }

        stick = ApplyStickDeadzone(gamepad.leftStick.ReadValue());
        if (gamepad.buttonSouth.wasPressedThisFrame && canJump)
            jumpRequested = true;
    }

    private void FixedUpdate()
    {
        if (grounded && body.linearVelocity.y <= 0.1f)
            canJump = true;

        ApplyStickTilt();

        if (!jumpRequested)
            return;

        jumpRequested = false;
        if (!canJump)
            return;

        canJump = false;
        grounded = false;
        if (body.isKinematic)
            body.isKinematic = false;

        Vector3 up = transform.up;
        Vector3 velocity = body.linearVelocity;
        float alongUp = Vector3.Dot(velocity, up);
        if (alongUp < 0f)
            velocity -= up * alongUp;

        body.linearVelocity = velocity + up * jumpImpulse;
        body.WakeUp();
        grounded = false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        UpdateGrounded(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        UpdateGrounded(collision);
    }

    private void UpdateGrounded(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (Vector3.Dot(collision.GetContact(i).normal, Vector3.up) > 0.5f)
            {
                grounded = true;
                return;
            }
        }
    }

    private void ApplyStickTilt()
    {
        Vector3 pivot = GetPivotWorld();
        Quaternion targetRotation = uprightRotation;

        if (stick.sqrMagnitude > 0f)
        {
            Vector3 leanDirection = new Vector3(stick.x, 0f, stick.y);
            Vector3 axis = Vector3.Cross(Vector3.up, leanDirection);
            if (axis.sqrMagnitude > 0.0001f)
            {
                float angle = maxTiltAngle * stick.magnitude;
                targetRotation = Quaternion.AngleAxis(angle, axis.normalized) * uprightRotation;
            }
        }

        Quaternion delta = targetRotation * Quaternion.Inverse(body.rotation);
        body.rotation = targetRotation;
        body.position = pivot + delta * (body.position - pivot);
    }

    private Vector3 GetPivotWorld()
    {
        if (groundPoint != null)
            return groundPoint.position;

        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
            return transform.TransformPoint(box.center - Vector3.up * (box.size.y * 0.5f));

        return transform.position;
    }

    private Vector2 ApplyStickDeadzone(Vector2 value)
    {
        value = Vector2.ClampMagnitude(value, 1f);
        float magnitude = value.magnitude;
        if (magnitude < stickDeadzone)
            return Vector2.zero;

        return value.normalized * Mathf.InverseLerp(stickDeadzone, 1f, magnitude);
    }
}
