using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(AudioSource))]
public class SoundControl : MonoBehaviour
{
    [SerializeField] private AudioClip jumpSFX;
    [SerializeField] private AudioClip soccerHitSFX;

    private AudioSource audioSource;
    private S_GamepadAssign gamepadAssign;
    private S_PlayerControl playerControl;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        gamepadAssign = GetComponent<S_GamepadAssign>();
        playerControl = GetComponent<S_PlayerControl>();
    }

    private void Update()
    {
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