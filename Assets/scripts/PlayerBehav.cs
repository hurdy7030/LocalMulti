using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider))]
public class PlayerBehav : MonoBehaviour
{
    [SerializeField, Range(1, 2)]
    private int controllerNumber = 1;

    private static readonly Gamepad[] controllerSlots = new Gamepad[2];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetControllerSlots()
    {
        System.Array.Clear(controllerSlots, 0, controllerSlots.Length);
    }

    private Gamepad GetAssignedGamepad()
    {
        // Keep connected pads in their slots even when the other pad disconnects.
        foreach (Gamepad pad in Gamepad.all)
        {
            if (System.Array.IndexOf(controllerSlots, pad) >= 0)
                continue;

            for (int i = 0; i < controllerSlots.Length; i++)
            {
                if (controllerSlots[i] == null || !controllerSlots[i].added)
                {
                    controllerSlots[i] = pad;
                    break;
                }
            }
        }

        int slot = controllerNumber - 1;
        if (slot < 0 || slot >= controllerSlots.Length)
            return null;

        Gamepad assigned = controllerSlots[slot];
        return assigned != null && assigned.added && assigned.enabled ? assigned : null;
    }

    [SerializeField, Range(0f, 80f)]
    private float maxTiltAngle = 30f;

    [SerializeField, Min(0f)]
    private float jumpImpulse = 8f;

    [SerializeField, Min(0f)]
    private float rotationImpulse = 2f;

    [SerializeField, Min(0f)]
    private float rotationHopImpulse = 2f;

    [SerializeField, Min(0f)]
    private float maxTiltAngularVelocity = 8f;

    [SerializeField, Range(0f, 0.4f)]
    private float stickDeadzone = 0.12f;

    private readonly Queue<int> rotationRequests = new Queue<int>(); // Queue for rotation requests
    private bool rotationPhysics;
    private Quaternion previousInputTilt = Quaternion.identity;

    private readonly Dictionary<Collider, Vector3> groundContacts = new Dictionary<Collider, Vector3>();
    private readonly Collider[] overlapBuffer = new Collider[16];
    private Rigidbody body;
    private BoxCollider boxCollider;
    private Vector3 footPosition;
    private Vector3 localFoot;
    private const float CollisionSkin = 0.02f;
    private Vector3 uprightOffset;
    private Quaternion uprightRotation;
    private Vector2 stick;
    private Vector3 recentTiltAngularVelocity;
    private float lastTiltMotionTime = float.NegativeInfinity;
    private const float TiltMomentumWindow = 0.15f;
    private bool jumpRequested;
    private bool airborne;
    private Vector3 airVelocity;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        if (body == null)
        {
            Debug.LogError("PlayerBehav requires the player's existing Rigidbody.", this);
            enabled = false;
            return;
        }

        boxCollider = GetComponent<BoxCollider>();
        localFoot = boxCollider.center - Vector3.up * (boxCollider.size.y * 0.5f);

        footPosition = transform.TransformPoint(localFoot);
        uprightOffset = transform.position - footPosition;
        uprightRotation = transform.rotation;
        body.isKinematic = true;
    }

    private void Update()
    {
        Gamepad gamepad = GetAssignedGamepad();
        if (gamepad == null)
        {
            stick = Vector2.zero;
            jumpRequested = false;
            rotationRequests.Clear();
            return;
        }
        if (gamepad != null)
        {
            // Opposite impulses around the player's local Z axis.
            if (gamepad.buttonWest.wasPressedThisFrame)
                rotationRequests.Enqueue(-1);
            if (gamepad.buttonNorth.wasPressedThisFrame)
                rotationRequests.Enqueue(1);
        }

        stick = ApplyStickDeadzone(gamepad != null ? gamepad.leftStick.ReadValue() : Vector2.zero);
        if (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame)
            jumpRequested = true;
    }
    private void FixedUpdate()
    {
        bool hasRotationInput = rotationRequests.Count > 0;
        if (hasRotationInput)
        {
            bool shouldHop = IsGroundedForRotationHop();
            if (body.isKinematic)
            {
                body.isKinematic = false;
                if (!rotationPhysics)
                    body.angularVelocity = recentTiltAngularVelocity;
                if (airborne)
                    body.linearVelocity = airVelocity;
                airborne = false;
                airVelocity = Vector3.zero;
            }
            rotationPhysics = true; 
            if (shouldHop)
            {
                body.AddForce(Vector3.up * rotationHopImpulse, ForceMode.Impulse);
                groundContacts.Clear();
            }
            while (rotationRequests.Count > 0)
                body.AddRelativeTorque(Vector3.forward * (rotationRequests.Dequeue() * rotationImpulse),
                    ForceMode.Impulse);
            body.WakeUp();
        }

        Vector3 leanDirection = new Vector3(stick.x, 0f, stick.y);
        Quaternion tilt = stick.sqrMagnitude > 0f ? Quaternion.AngleAxis(maxTiltAngle * stick.magnitude, Vector3.Cross(Vector3.up, leanDirection).normalized) : Quaternion.identity;
        
        Quaternion targetRotation = tilt * uprightRotation;
        Quaternion rotationDelta = rotationPhysics ? tilt * Quaternion.Inverse(previousInputTilt) : targetRotation * Quaternion.Inverse(body.rotation);
        previousInputTilt = tilt;
        GetShortestAngleAxis(rotationDelta, out float angle, out Vector3 axis);
        Vector3 tiltAngularVelocity = Mathf.Abs(angle) > 0.001f
            ? axis.normalized * (angle * Mathf.Deg2Rad / Time.fixedDeltaTime)
            : Vector3.zero;

        // Retain recent stick motion across physics ticks so a slightly later A press
        // still inherits the rotation. Holding the stick still lets this expire.
        if (Mathf.Abs(angle) > 0.001f)
        {
            recentTiltAngularVelocity = Vector3.ClampMagnitude(tiltAngularVelocity, maxTiltAngularVelocity);
            lastTiltMotionTime = Time.fixedTime;
        }
        else if (Time.fixedTime - lastTiltMotionTime > TiltMomentumWindow)
        {
            recentTiltAngularVelocity = Vector3.zero;
        }

        if (rotationPhysics)
        {
            // Stick changes add rotation without overwriting X/Y torque or physics motion.
            ApplyCappedTiltTorque(tiltAngularVelocity);
        }
        else
        {
            body.rotation = targetRotation;

            if (airborne)
            {
                airVelocity += Physics.gravity * Time.fixedDeltaTime;
                Vector3 proposedPosition = footPosition + airVelocity * Time.fixedDeltaTime + tilt * uprightOffset;
                Vector3 motion = proposedPosition - body.position;
                Vector3 vertical = new Vector3(0f, motion.y, 0f);
                Vector3 horizontal = new Vector3(motion.x, 0f, motion.z);

                body.position += SweepKinematic(vertical, false, out RaycastHit verticalHit, out bool hitVertical);
                if (hitVertical)
                {
                    bool floorHit = Vector3.Dot(verticalHit.normal, Vector3.up) > 0.5f;
                    if (floorHit)
                    {
                        if (airVelocity.y <= 0.1f)
                        {
                            airVelocity.y = 0f;
                            airborne = false;
                        }
                    }
                    else
                    {
                        airVelocity = Vector3.ProjectOnPlane(airVelocity, verticalHit.normal);
                    }
                }

                body.position += SweepKinematic(horizontal, true, out RaycastHit wallHit, out bool hitWall);
                if (hitWall)
                    airVelocity = Vector3.ProjectOnPlane(airVelocity, wallHit.normal);

                footPosition = body.position - tilt * uprightOffset;
            }
            else
            {
                body.position = footPosition + tilt * uprightOffset;
            }

            DepenetrateKinematic(tilt);
            if (airborne)
                TryLandKinematicJump();
        }

        if (!jumpRequested)
            return;

        jumpRequested = false;
        Vector3 launchDirection = body.rotation * Vector3.up;
        if (rotationPhysics)
        {
            Vector3 launchFoot = body.position + body.rotation * Vector3.Scale(localFoot, transform.lossyScale);
            body.AddForceAtPosition(launchDirection * jumpImpulse, launchFoot, ForceMode.Impulse);
            body.WakeUp();
            return;
        }

        airborne = true;
        airVelocity = launchDirection * (jumpImpulse / body.mass);
        groundContacts.Clear();
    }

    private Vector2 ApplyStickDeadzone(Vector2 value)
    {
        value = Vector2.ClampMagnitude(value, 1f);
        float magnitude = value.magnitude;
        if (magnitude < stickDeadzone)
            return Vector2.zero;

        return value.normalized * Mathf.InverseLerp(stickDeadzone, 1f, magnitude);
    }

    private static void GetShortestAngleAxis(Quaternion rotation, out float angle, out Vector3 axis)
    {
        if (rotation.w < 0f)
            rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);

        rotation.ToAngleAxis(out angle, out axis);
        if (angle > 180f)
            angle -= 360f;

        if (axis.sqrMagnitude < 0.0001f)
        {
            angle = 0f;
            axis = Vector3.up;
        }
    }

    private void ApplyCappedTiltTorque(Vector3 tiltAngularVelocity)
    {
        if (tiltAngularVelocity.sqrMagnitude < 0.0001f)
            return;

        Vector3 delta = Vector3.ClampMagnitude(tiltAngularVelocity, maxTiltAngularVelocity);
        Vector3 current = body.angularVelocity;
        float maxSpeed = maxTiltAngularVelocity;
        float maxSpeedSq = maxSpeed * maxSpeed;

        // Stick torque must not keep stacking past the cap. Existing button spin
        // above the cap is left alone, but cannot be increased by the stick.
        if (current.sqrMagnitude >= maxSpeedSq)
        {
            float speed = current.magnitude;
            float addedAlong = Vector3.Dot(delta, current / speed);
            if (addedAlong <= 0f)
                body.AddTorque(delta, ForceMode.VelocityChange);
            return;
        }

        Vector3 proposed = current + delta;
        if (proposed.sqrMagnitude > maxSpeedSq)
            delta = Vector3.ClampMagnitude(proposed, maxSpeed) - current;

        if (delta.sqrMagnitude > 0.0001f)
            body.AddTorque(delta, ForceMode.VelocityChange);
    }

    private Vector3 SweepKinematic(Vector3 motion, bool ignoreFloor, out RaycastHit hit, out bool blocked)
    {
        hit = default;
        blocked = false;
        float distance = motion.magnitude;
        if (distance < 0.0001f)
            return Vector3.zero;

        Vector3 direction = motion / distance;
        float nearest = distance;
        foreach (RaycastHit candidate in body.SweepTestAll(direction, distance, QueryTriggerInteraction.Ignore))
        {
            if (candidate.collider == boxCollider || candidate.collider.attachedRigidbody == body)
                continue;
            if (candidate.distance <= CollisionSkin)
                continue;
            if (ignoreFloor && Vector3.Dot(candidate.normal, Vector3.up) > 0.5f)
                continue;
            if (candidate.distance >= nearest)
                continue;

            nearest = candidate.distance;
            hit = candidate;
            blocked = true;
        }

        if (!blocked)
            return motion;

        return direction * Mathf.Max(0f, nearest - CollisionSkin);
    }

    private void DepenetrateKinematic(Quaternion tilt)
    {
        Vector3 extents = Vector3.Scale(boxCollider.size * 0.5f, transform.localScale);
        Vector3 center = body.position + body.rotation * Vector3.Scale(boxCollider.center, transform.localScale);
        int count = Physics.OverlapBoxNonAlloc(center, extents, overlapBuffer, body.rotation,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        Vector3 push = Vector3.zero;
        for (int i = 0; i < count; i++)
        {
            Collider other = overlapBuffer[i];
            if (other == null || other == boxCollider || other.attachedRigidbody == body)
                continue;

            if (!Physics.ComputePenetration(boxCollider, body.position, body.rotation,
                    other, other.transform.position, other.transform.rotation,
                    out Vector3 direction, out float distance))
                continue;

            bool floor = Vector3.Dot(direction, Vector3.up) > 0.5f;
            if (floor && (!airborne || airVelocity.y > 0.1f))
                continue;

            push += direction * distance;
            if (airborne)
                airVelocity = Vector3.ProjectOnPlane(airVelocity, direction);
        }

        if (push.sqrMagnitude < 0.0000001f)
            return;

        body.position += push;
        footPosition = body.position - tilt * uprightOffset;
    }

    private void TryLandKinematicJump()
    {
        if (airVelocity.y > 0.1f)
            return;

        Vector3 origin = footPosition + Vector3.up * 0.1f;
        foreach (RaycastHit hit in Physics.RaycastAll(origin, Vector3.down, 0.2f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.attachedRigidbody == body || Vector3.Dot(hit.normal, Vector3.up) <= 0.5f)
                continue;

            footPosition = hit.point;
            airVelocity = Vector3.zero;
            airborne = false;
            return;
        }
    }

    private bool IsGroundedForRotationHop()
    {
        if (!body.isKinematic)
            return groundContacts.Count > 0 && body.linearVelocity.y <= 0.1f;

        // Kinematic players do not receive contacts against static ground.
        // Check beneath the fixed foot instead of assuming tilt control means grounded.
        Vector3 origin = footPosition + Vector3.up * 0.1f;
        foreach (RaycastHit hit in Physics.RaycastAll(origin, Vector3.down, 0.2f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.attachedRigidbody != body && Vector3.Dot(hit.normal, Vector3.up) > 0.5f)
                return true;
        }

        return false;
    }
    private void OnCollisionEnter(Collision collision)
    {
        UpdateGroundContact(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        UpdateGroundContact(collision);
    }

    private void OnCollisionExit(Collision collision)
    {
        groundContacts.Remove(collision.collider);
    }

    private void UpdateGroundContact(Collision collision)
    {
        if (!rotationPhysics)
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);
            if (Vector3.Dot(contact.normal, Vector3.up) > 0.5f)
            {
                groundContacts[collision.collider] = contact.point;
                return;
            }
        }

        groundContacts.Remove(collision.collider);
    }

}