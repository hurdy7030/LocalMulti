using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(S_PlayerControl))]
[RequireComponent(typeof(S_GamepadAssign))]
public class S_SuperJump : MonoBehaviour
{
    private const float ImpulseBonus = 3f;

    private S_PlayerControl player;
    private S_GamepadAssign gamepadAssign;
    private bool bonusApplied;

    private void Awake()
    {
        player = GetComponent<S_PlayerControl>();
        gamepadAssign = GetComponent<S_GamepadAssign>();
    }

    private void OnDisable()
    {
        if (bonusApplied)
            SetBonus(false);
    }

    private void Update()
    {
        Gamepad gamepad = gamepadAssign.GetAssignedGamepad();
        bool held = gamepad != null && gamepad.rightTrigger.isPressed;
        if (held != bonusApplied)
            SetBonus(held);
    }

    private void SetBonus(bool apply)
    {
        player.AdjustJumpImpulse(apply ? ImpulseBonus : -ImpulseBonus);
        bonusApplied = apply;
    }
}
