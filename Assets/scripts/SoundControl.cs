using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(AudioSource))]
public class SoundControl : MonoBehaviour
{
    [SerializeField] private AudioClip jumpSFX;
    [SerializeField] private AudioClip soccerHitSFX;
    [SerializeField] private AudioClip hitSFX;

    private AudioSource audioSource;
    private S_GamepadAssign gamepadAssign;
    private S_PlayerControl playerControl;
    private S_PlayerDam playerDamage;
    private bool wasStunned;
    // Read the actual damage state without changing S_PlayerDam or duplicating its hit rules.
    private static readonly FieldInfo stunnedField = typeof(S_PlayerDam).GetField(
        "stunned", BindingFlags.Instance | BindingFlags.NonPublic);

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        gamepadAssign = GetComponent<S_GamepadAssign>();
        playerControl = GetComponent<S_PlayerControl>();
        playerDamage = GetComponent<S_PlayerDam>();
    }

    private void Update()
    {
        // Damage temporarily disables player control, so check audio before that guard.
        bool stunnedNow = playerDamage != null && playerDamage.isActiveAndEnabled &&
            stunnedField != null && (bool)stunnedField.GetValue(playerDamage);
        if (stunnedNow && !wasStunned)
            Play(hitSFX);
        wasStunned = stunnedNow;
        if (playerControl == null || !playerControl.isActiveAndEnabled ||
            gamepadAssign == null)
            return;

        Gamepad gamepad = gamepadAssign.GetAssignedGamepad();
        // Sound is triggered by the A press, independently of jump eligibility.
        if (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame)
            Play(jumpSFX);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isActiveAndEnabled || playerControl == null ||
            collision.contactCount == 0 || collision.rigidbody == null)
            return;

        Rigidbody ballBody = collision.rigidbody;
        BallBehav ball = ballBody.GetComponent<BallBehav>();
        if (ball == null || !ball.isActiveAndEnabled || ballBody.isKinematic)
            return;

        Play(soccerHitSFX);
    }

    private void Play(AudioClip clip)
    {
        if (clip != null && audioSource != null && audioSource.isActiveAndEnabled)
            audioSource.PlayOneShot(clip);
    }
}