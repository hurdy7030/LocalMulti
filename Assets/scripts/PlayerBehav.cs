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

    private readonly Queue<int> rotationRequests = new Queue<int>(); // Queue for rotation requests
    private bool rotationPhysics;
    private Quaternion previousInputTilt = Quaternion.identity;

    private readonly Dictionary<Collider, Vector3> groundContacts = new Dictionary<Collider, Vector3>();
    private Rigidbody body;
    private Vector3 footPosition;
    private Vector3 localFoot;
    private Vector3 uprightOffset;
    private Quaternion uprightRotation;
    private Vector2 stick;
    private Vector3 recentTiltAngularVelocity;
    private float lastTiltMotionTime = float.NegativeInfinity;
    private const float TiltMomentumWindow = 0.15f;
    private bool tiltControl = true;
    private bool jumpRequested;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        if (body == null)
        {
            Debug.LogError("PlayerBehav requires the player's existing Rigidbody.", this);
            enabled = false;
            return;
        }

        BoxCollider box = GetComponent<BoxCollider>();
        localFoot = box.center - Vector3.up * (box.size.y * 0.5f);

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

        if (!tiltControl)
            return;

        stick = gamepad != null ? gamepad.leftStick.ReadValue() : Vector2.zero;
        stick = Vector2.ClampMagnitude(stick, 1f);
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
                body.isKinematic = false; // Unkinematic the body
                if (!rotationPhysics)
            body.angularVelocity = recentTiltAngularVelocity; // Set the angular velocity to the recent tilt angular velocity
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

        if (rotationPhysics && !hasRotationInput && groundContacts.Count > 0 && body.IsSleeping())
            RestoreTiltControl();

        if (!tiltControl)
        {
            // Sleeping bodies no longer receive OnCollisionStay, so retain contacts
            // until an exit and check sleep here instead of in the collision callback.
            if (groundContacts.Count > 0 && body.IsSleeping())
                RestoreTiltControl();
            return;
        }
 
        Vector3 leanDirection = new Vector3(stick.x, 0f, stick.y);
        Quaternion tilt = stick.sqrMagnitude > 0f ? Quaternion.AngleAxis(maxTiltAngle * stick.magnitude, Vector3.Cross(Vector3.up, leanDirection).normalized) : Quaternion.identity;
        
        Quaternion targetRotation = tilt * uprightRotation;
        Quaternion rotationDelta = rotationPhysics ? tilt * Quaternion.Inverse(previousInputTilt) : targetRotation * Quaternion.Inverse(body.rotation);
        previousInputTilt = tilt;
        // Use the shortest rotation and convert degrees per physics step to radians/second.
        if (rotationDelta.w < 0f)
            rotationDelta = new Quaternion(-rotationDelta.x, -rotationDelta.y,
                -rotationDelta.z, -rotationDelta.w);
        rotationDelta.ToAngleAxis(out float angle, out Vector3 axis);
        Vector3 tiltAngularVelocity = angle > 0.001f
            ? axis.normalized * (angle * Mathf.Deg2Rad / Time.fixedDeltaTime)
            : Vector3.zero;

        // Retain recent stick motion across physics ticks so a slightly later A press
        // still inherits the rotation. Holding the stick still lets this expire.
        if (angle > 0.001f)
        {
            recentTiltAngularVelocity = Vector3.ClampMagnitude(tiltAngularVelocity, body.maxAngularVelocity);
            lastTiltMotionTime = Time.fixedTime;
        }
        else if (Time.fixedTime - lastTiltMotionTime > TiltMomentumWindow)
        {
            recentTiltAngularVelocity = Vector3.zero;
        }

        if (rotationPhysics)
        {
            // Stick changes add rotation without overwriting X/Y torque or physics motion.
            if (angle > 0.001f)
                body.AddTorque(Vector3.ClampMagnitude(tiltAngularVelocity, body.maxAngularVelocity),
                    ForceMode.VelocityChange);
        }
        else
        {
            body.position = footPosition + tilt * uprightOffset;
            body.rotation = targetRotation;
        }

        if (!jumpRequested)
            return;

        jumpRequested = false;
        tiltControl = false;
        groundContacts.Clear();
        Vector3 launchDirection = body.rotation * Vector3.up;
        body.isKinematic = false;
        body.WakeUp();
        if (!rotationPhysics)
            body.angularVelocity = recentTiltAngularVelocity;
        Vector3 launchFoot = body.position + body.rotation * Vector3.Scale(localFoot, transform.lossyScale);
        body.AddForceAtPosition(launchDirection * jumpImpulse, launchFoot, ForceMode.Impulse);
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
        if (tiltControl && !rotationPhysics)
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

    private void RestoreTiltControl()
    {
        // Stand on the new support point, including when the box landed on its side.
        foreach (Vector3 point in groundContacts.Values)
        {
            footPosition = point;
            break;
        }

        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.isKinematic = true;
        body.position = footPosition + uprightOffset;
        body.rotation = uprightRotation;
        groundContacts.Clear();
        stick = Vector2.zero;
        recentTiltAngularVelocity = Vector3.zero;
        lastTiltMotionTime = float.NegativeInfinity;
        jumpRequested = false;
        tiltControl = true;
        rotationPhysics = false;
        previousInputTilt = Quaternion.identity;
    }
}