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

    [SerializeField]
    private Transform middlePoint;

    [SerializeField, Range(0f, 80f)]
    private float maxTiltAngle = 30f;

    [SerializeField, Range(0f, 0.4f)]
    private float stickDeadzone = 0.12f;

    [SerializeField, Min(0.01f)]
    private float spinDuration = 0.35f;

    //add player2 reverse spine option
    [SerializeField]
    private bool reverseSpinDirection = false;

    private S_GamepadAssign gamepadAssign;
    private Rigidbody body;
    private Quaternion uprightRotation;
    private Quaternion currentTiltRotation;
    private Vector3 spinAnchorPosition;
    private Vector3 spinPivotPosition;
    private Vector3 spinPivotOffset;
    private Quaternion spinBaseRotation;
    private Vector2 stick;
    private bool jumpRequested;
    private bool spinRequested;
    private bool spinning;
    // 改动
    public bool IsSpinning => spinning;
    private float spinAngle;
    private float spinSign = -1f;
    private bool canJump = true;
    private bool grounded;
    private bool gameStarted;
    private bool acceptGameplayButtons;

    private void Awake()
    {
        gamepadAssign = GetComponent<S_GamepadAssign>();
        body = GetComponent<Rigidbody>();
        uprightRotation = transform.rotation;
        currentTiltRotation = uprightRotation;

        if (groundPoint == null || middlePoint == null)
        {
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child == transform)
                    continue;
                if (groundPoint == null && child.name == "GroundPoint")
                    groundPoint = child;
                else if (middlePoint == null && child.name == "MiddlePoint")
                    middlePoint = child;
            }
        }
    }

    private void OnEnable()
    {
        S_StartGameManager.OnGameStart += HandleGameStart;
        gameStarted = S_StartGameManager.GameStart;
        acceptGameplayButtons = gameStarted;
    }

    private void OnDisable()
    {
        S_StartGameManager.OnGameStart -= HandleGameStart;
    }

    private void HandleGameStart()
    {
        gameStarted = true;
        jumpRequested = false;
        spinRequested = false;
    }

    private void LateUpdate()
    {
        acceptGameplayButtons = gameStarted;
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
        if (!acceptGameplayButtons)
            return;

        if (gamepad.buttonSouth.wasPressedThisFrame && canJump)
            jumpRequested = true;
        if (!spinning && !spinRequested)
        {
            if (gamepad.buttonWest.wasPressedThisFrame)
                RequestSpin(false);
            // 改动
            else if (gamepad.buttonEast.wasPressedThisFrame || gamepad.buttonNorth.wasPressedThisFrame)
                RequestSpin(true);
        }
    }

    private void FixedUpdate()
    {
        if (grounded && body.linearVelocity.y <= 0.1f)
            canJump = true;

        if (!gameStarted)
            return;

        if (spinRequested && !spinning)
        {
            spinRequested = false;
            spinning = true;
            spinAngle = 0f;
            spinAnchorPosition = body.position;
            spinBaseRotation = currentTiltRotation;
            spinPivotPosition = middlePoint != null ? middlePoint.position : body.position;
            spinPivotOffset = Quaternion.Inverse(spinBaseRotation) * (body.position - spinPivotPosition);
            body.isKinematic = true;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        if (spinning)
        {
            spinAngle += 360f / spinDuration * Time.fixedDeltaTime;
            if (spinAngle >= 360f)
            {
                spinAngle = 0f;
                spinning = false;
                body.rotation = spinBaseRotation;
                body.position = spinAnchorPosition;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = false;
            }
            else
            {
                Quaternion spinRotation = spinBaseRotation * Quaternion.AngleAxis(spinSign * spinAngle, Vector3.forward);
                body.rotation = spinRotation;
                body.position = spinPivotPosition + spinRotation * spinPivotOffset;
            }
        }
        else
        {
            ApplyStickTilt();
        }

        if (spinning)
            jumpRequested = false;

        if (!jumpRequested || spinning)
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

    public void AdjustJumpImpulse(float amount)
    {
        jumpImpulse = Mathf.Max(0f, jumpImpulse + amount);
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

    private void RequestSpin(bool opposite)
    {
        spinRequested = true;
        bool reversed = reverseSpinDirection ^ opposite;
        spinSign = reversed ? 1f : -1f;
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

        Quaternion delta = targetRotation * Quaternion.Inverse(currentTiltRotation);
        currentTiltRotation = targetRotation;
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

        return transform.position; //??? 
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
