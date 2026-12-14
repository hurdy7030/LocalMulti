using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

[DefaultExecutionOrder(-200)]
[RequireComponent(typeof(Rigidbody), typeof(S_PlayerControl))]
public class S_PlayerDam : MonoBehaviour
{
    [SerializeField, Min(0f)] private float ballSpeedThreshold = 9f;
    [SerializeField, Min(0f)] private float knockbackSpeed = 6f;
    [SerializeField, Min(0f)] private float upwardSpeed = 3f;
    [SerializeField, Min(0f)] private float hitStopDuration = 0.08f;
    [SerializeField, Min(0f)] private float flashDuration = 0.12f;
    [SerializeField, Min(0.01f)] private float controlLockDuration = 0.35f;

    private static readonly List<S_PlayerDam> players = new List<S_PlayerDam>();
    private sealed class BallState
    {
        public Rigidbody body;
        public S_PlayerDam owner;
        public Vector3 incomingVelocity;
        public float sampleTime = float.NegativeInfinity;
    }
    private static readonly Dictionary<BallBehav, BallState> balls = new Dictionary<BallBehav, BallState>();
    private static readonly Dictionary<S_PlayerControl, bool> pausedControls = new Dictionary<S_PlayerControl, bool>();
    private static bool paused;
    private static float resumeAt;
    private static float previousTimeScale;

    private Rigidbody body;
    private S_PlayerControl control;
    private bool stunned;
    private bool restoreControl;
    private bool launchPending;
    private bool leftGround;
    private Vector3 launchVelocity;
    private bool previousUseGravity;
    private readonly HashSet<Collider> groundContacts = new HashSet<Collider>();
    private float recoverAt;
    private float flashUntil;
    private bool flashing;
    private Renderer[] renderers;
    private Material[][] originalMaterials;
    private Material[][] whiteMaterials;

    // Compatibility adapter: cancel the current spin without editing S_PlayerControl.
    private static FieldInfo Field(string name) => typeof(S_PlayerControl).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo spinningField = Field("spinning");
    private static readonly FieldInfo spinRequestField = Field("spinRequested");
    private static readonly FieldInfo jumpRequestField = Field("jumpRequested");
    private static readonly FieldInfo uprightField = Field("uprightRotation");
    private static readonly FieldInfo tiltField = Field("currentTiltRotation");
    private static readonly FieldInfo groundedField = Field("grounded");
    private static readonly FieldInfo canJumpField = Field("canJump");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        if (paused) Time.timeScale = previousTimeScale;
        ResetMatch();
    }

    public static void ResetMatch()
    {
        paused = false;
        resumeAt = 0f;
        previousTimeScale = 1f;
        players.Clear();
        balls.Clear();
        pausedControls.Clear();
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        control = GetComponent<S_PlayerControl>();
        renderers = GetComponentsInChildren<Renderer>(true);
        originalMaterials = new Material[renderers.Length][];
        whiteMaterials = new Material[renderers.Length][];
        for (int i = 0; i < renderers.Length; i++)
        {
            originalMaterials[i] = renderers[i].sharedMaterials;
            whiteMaterials[i] = new Material[originalMaterials[i].Length];
            for (int j = 0; j < originalMaterials[i].Length; j++)
            {
                Material source = originalMaterials[i][j];
                if (source == null) continue;
                Material white = new Material(source);
                if (white.HasProperty("_BaseMap")) white.SetTexture("_BaseMap", Texture2D.whiteTexture);
                if (white.HasProperty("_MainTex")) white.SetTexture("_MainTex", Texture2D.whiteTexture);
                if (white.HasProperty("_BaseColor")) white.SetColor("_BaseColor", Color.white);
                if (white.HasProperty("_Color")) white.SetColor("_Color", Color.white);
                if (white.HasProperty("_EmissionMap")) white.SetTexture("_EmissionMap", Texture2D.whiteTexture);
                if (white.HasProperty("_EmissionColor"))
                {
                    white.EnableKeyword("_EMISSION");
                    white.SetColor("_EmissionColor", Color.white * 2f);
                }
                whiteMaterials[i][j] = white;
            }
        }
        foreach (BallBehav ball in FindObjectsByType<BallBehav>(FindObjectsSortMode.None))
            RegisterBall(ball);
    }

    private void OnEnable() { players.Add(this); }

    private static BallState RegisterBall(BallBehav ball)
    {
        if (!balls.TryGetValue(ball, out BallState state))
        {
            state = new BallState { body = ball.GetComponent<Rigidbody>() };
            balls.Add(ball, state);
            if (ball.GetComponent<S_PlayerDamBallContact>() == null)
                ball.gameObject.AddComponent<S_PlayerDamBallContact>();
        }
        return state;
    }

    internal static void OnBallEnvironmentContact(BallBehav ball, Collision collision)
    {
        if (ball == null || !balls.TryGetValue(ball, out BallState state)) return;
        S_PlayerDam player = collision.rigidbody != null
            ? collision.rigidbody.GetComponent<S_PlayerDam>()
            : collision.collider.GetComponentInParent<S_PlayerDam>();
        // Player-side callbacks handle spin priority, ownership and damage together.
        // Do not clear ownership here after that callback has assigned a new kicker.
        if (player != null && player.isActiveAndEnabled) return;
        if (player == state.owner && player != null) return;
        state.owner = null;
    }

    private void FixedUpdate()
    {
        if (stunned)
        {
            if (launchPending)
            {
                // Apply after hit stop, before the next physics simulation.
                body.isKinematic = false;
                body.useGravity = true;
                body.linearVelocity = Vector3.zero;
                body.AddForce(launchVelocity * body.mass, ForceMode.Impulse);
                body.WakeUp();
                launchPending = false;
            }
            else if (groundContacts.Count == 0)
            {
                leftGround = true;
            }
        }
        // Sample before the physics solver changes the ball velocity on impact.
        foreach (BallState state in balls.Values)
        {
            if (state.body == null || state.sampleTime == Time.fixedTime) continue;
            state.incomingVelocity = state.body.linearVelocity;
            state.sampleTime = Time.fixedTime;
        }
    }

    private void Update()
    {
        if (paused && Time.unscaledTime >= resumeAt) EndHitStop();
        if (stunned && !paused && Time.time >= recoverAt)
        {
            stunned = false;
            body.useGravity = previousUseGravity;
            // Resume control from the current physical pose, including while airborne.
            tiltField?.SetValue(control, body.rotation);
            groundedField?.SetValue(control, groundContacts.Count > 0);
            canJumpField?.SetValue(control, groundContacts.Count > 0);
            control.enabled = restoreControl;
        }
        // Scaled time holds the white flash through the global hit stop.
        if (flashing && !paused && Time.time >= flashUntil) SetFlash(false);
    }

    private void OnCollisionEnter(Collision collision)
    {
        TrackGround(collision);
        if (!isActiveAndEnabled || collision.rigidbody == null) return;
        BallBehav ball = collision.rigidbody.GetComponent<BallBehav>();
        if (ball != null)
        {
            BallState state = RegisterBall(ball);
            if (!stunned && control.IsSpinning)
            {
                state.owner = this;
                return;
            }
            if (state.owner == this) return;
            // A non-spinning opponent makes the ball neutral, even if already stunned.
            state.owner = null;
            if (stunned) return;
            Vector3 incoming = state.sampleTime == Time.fixedTime
                ? state.incomingVelocity : collision.rigidbody.linearVelocity;
            if (incoming.magnitude < ballSpeedThreshold) return;
            ReceiveHit(incoming);
            return;
        }

        S_PlayerDam attacker = collision.rigidbody.GetComponent<S_PlayerDam>();
        if (attacker != null && attacker != this && !attacker.stunned && attacker.control.IsSpinning && !stunned)
        {
            ReceiveHit(transform.position - attacker.transform.position);
            Camera mainCamera = Camera.main;
            if (mainCamera != null && mainCamera.TryGetComponent<CameraShake>(out CameraShake shake))
                shake.Shake();
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        TrackGround(collision);
    }

    private void OnCollisionExit(Collision collision)
    {
        groundContacts.Remove(collision.collider);
    }

    private void TrackGround(Collision collision)
    {
        if (!stunned) return;
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (Vector3.Dot(collision.GetContact(i).normal, Vector3.up) > 0.5f)
            {
                groundContacts.Add(collision.collider);
                return;
            }
        }
        groundContacts.Remove(collision.collider);
    }

    private void ReceiveHit(Vector3 direction)
    {
        if (stunned) return;
        restoreControl = pausedControls.TryGetValue(control, out bool wasEnabled) ? wasEnabled : control.enabled;
        stunned = true;
        previousUseGravity = body.useGravity;
        leftGround = false;
        groundContacts.Clear();
        recoverAt = Time.time + controlLockDuration;
        control.enabled = false;
        spinningField?.SetValue(control, false);
        spinRequestField?.SetValue(control, false);
        jumpRequestField?.SetValue(control, false);
        groundedField?.SetValue(control, false);
        canJumpField?.SetValue(control, false);
        if (uprightField != null)
        {
            Quaternion upright = (Quaternion)uprightField.GetValue(control);
            body.rotation = upright;
            tiltField?.SetValue(control, upright);
        }
        body.isKinematic = false;
        body.angularVelocity = Vector3.zero;
        Vector3 away = Vector3.ProjectOnPlane(direction, Vector3.up);
        if (away.sqrMagnitude < 0.0001f) away = transform.right;
        launchVelocity = away.normalized * knockbackSpeed + Vector3.up * upwardSpeed;
        launchPending = true;
        body.WakeUp();
        SetFlash(true);
        flashUntil = Time.time + flashDuration;
        BeginHitStop(hitStopDuration);
    }

    private static void BeginHitStop(float duration)
    {
        if (duration <= 0f) return;
        if (!paused)
        {
            previousTimeScale = Time.timeScale;
            paused = true;
            resumeAt = Time.unscaledTime;
            foreach (S_PlayerDam player in players)
            {
                if (player.control == null) continue;
                pausedControls[player.control] = player.stunned ? player.restoreControl : player.control.enabled;
                player.control.enabled = false;
            }
            Time.timeScale = 0f;
        }
        resumeAt = Mathf.Max(resumeAt, Time.unscaledTime + duration);
    }

    private static void EndHitStop()
    {
        if (!paused) return;
        paused = false;
        Time.timeScale = previousTimeScale;
        foreach (var entry in pausedControls)
        {
            if (entry.Key == null) continue;
            S_PlayerDam damage = entry.Key.GetComponent<S_PlayerDam>();
            entry.Key.enabled = entry.Value && (damage == null || !damage.stunned);
        }
        pausedControls.Clear();
    }

    private void SetFlash(bool value)
    {
        flashing = value;
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null)
                renderers[i].sharedMaterials = value ? whiteMaterials[i] : originalMaterials[i];
    }

    private void OnDisable()
    {
        EndHitStop();
        if (stunned)
        {
            if (body != null) body.useGravity = previousUseGravity;
            if (control != null) control.enabled = restoreControl;
        }
        launchPending = false;
        groundContacts.Clear();
        stunned = false;
        if (renderers != null) SetFlash(false);
        players.Remove(this);
        foreach (BallState state in balls.Values)
            if (state.owner == this) state.owner = null;
    }

    private void OnDestroy()
    {
        if (whiteMaterials == null) return;
        foreach (Material[] materials in whiteMaterials)
            foreach (Material material in materials)
                if (material != null) Destroy(material);
    }
}

// Runtime-only ball collision relay, kept in this file so BallBehav stays unchanged.
[AddComponentMenu("")]
public sealed class S_PlayerDamBallContact : MonoBehaviour
{
    private BallBehav ball;

    private void Awake()
    {
        ball = GetComponent<BallBehav>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isActiveAndEnabled)
            S_PlayerDam.OnBallEnvironmentContact(ball, collision);
    }
}
