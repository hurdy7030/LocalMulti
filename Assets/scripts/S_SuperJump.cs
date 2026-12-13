using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(S_PlayerControl))]
[RequireComponent(typeof(S_GamepadAssign))]
public class S_SuperJump : MonoBehaviour
{
    private const float ImpulseBonus = 3f;
    private const float BallHitImpulse = 7f;
    private const float BoostedLightIntensity = 20f;
    private const float RestLightIntensity = 1f;

    private S_PlayerControl player;
    private S_GamepadAssign gamepadAssign;
    private BallBehav soccerBall;
    private Light playerLight;
    private bool bonusApplied;

    private void Awake()
    {
        player = GetComponent<S_PlayerControl>();
        gamepadAssign = GetComponent<S_GamepadAssign>();

        GameObject ballObject = GameObject.Find("SoccerBall");
        if (ballObject != null)
            soccerBall = ballObject.GetComponent<BallBehav>();

        playerLight = FindPlayerLight();
    }

    private Light FindPlayerLight()
    {
        string lightName = gamepadAssign.ControllerNumber % 2 == 0 ? "Blue_Light" : "RED_Light";
        foreach (Light light in GetComponentsInChildren<Light>(true))
        {
            if (light.gameObject.name.Equals(lightName, System.StringComparison.OrdinalIgnoreCase))
                return light;
        }

        return null;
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
        if (soccerBall != null)
        {
            if (apply)
                soccerBall.BeginHitImpulseOverride(BallHitImpulse);
            else
                soccerBall.EndHitImpulseOverride();
        }

        if (playerLight != null)
            playerLight.intensity = apply ? BoostedLightIntensity : RestLightIntensity;

        bonusApplied = apply;
    }
}
