using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class S_UISelect : MonoBehaviour
{
    [SerializeField]
    private Button BeforeStartButton;
    [SerializeField]
    private Button BeforeEndButton;
    [SerializeField]
    private Button AfterStartButton;
    [SerializeField]
    private Button AfterEndButton;

    [SerializeField, Range(0.2f, 1f)]
    private float hoverDarken = 0.55f;

    [SerializeField, Range(0.2f, 0.9f)]
    private float stickThreshold = 0.5f;

    Button[] buttons;
    ColorBlock[] baseColors;
    int hoveredIndex;
    bool gameStarted;
    bool stickUpHeld;
    bool stickDownHeld;

    void Awake()
    {
        buttons = new[] { BeforeStartButton, BeforeEndButton, AfterStartButton, AfterEndButton };
        baseColors = new ColorBlock[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null)
                baseColors[i] = buttons[i].colors;
        }
    }

    void OnEnable()
    {
        S_StartGameManager.OnGameStart += HandleGameStart;
        gameStarted = S_StartGameManager.GameStart;
        if (!gameStarted)
            ShowHover(0);
    }

    void OnDisable()
    {
        S_StartGameManager.OnGameStart -= HandleGameStart;
    }

    void HandleGameStart()
    {
        gameStarted = true;
        RestoreColors();
    }

    void Update()
    {
        if (gameStarted || buttons == null || buttons.Length == 0)
            return;

        int direction = 0;
        bool confirm = false;
        bool stickUp = false;
        bool stickDown = false;

        foreach (Gamepad pad in Gamepad.all)
        {
            if (pad.dpad.up.wasPressedThisFrame)
                direction = -1;
            else if (pad.dpad.down.wasPressedThisFrame)
                direction = 1;

            float stickY = pad.leftStick.ReadValue().y;
            if (stickY >= stickThreshold)
                stickUp = true;
            else if (stickY <= -stickThreshold)
                stickDown = true;

            if (pad.buttonSouth.wasPressedThisFrame)
                confirm = true;
        }

        if (stickUp && !stickUpHeld)
            direction = -1;
        else if (stickDown && !stickDownHeld)
            direction = 1;

        stickUpHeld = stickUp;
        stickDownHeld = stickDown;

        if (direction != 0)
            ShowHover(hoveredIndex + direction);

        if (confirm)
            Confirm();
    }

    void ShowHover(int index)
    {
        if (buttons.Length == 0)
            return;

        hoveredIndex = (index % buttons.Length + buttons.Length) % buttons.Length;

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null)
                continue;

            ColorBlock colors = baseColors[i];
            if (i == hoveredIndex)
            {
                Color dark = colors.normalColor * hoverDarken;
                dark.a = colors.normalColor.a;
                colors.normalColor = dark;
                colors.highlightedColor = dark;
                colors.selectedColor = dark;
                colors.pressedColor = dark;
            }

            button.colors = colors;
        }
    }

    void RestoreColors()
    {
        if (buttons == null)
            return;

        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null)
                buttons[i].colors = baseColors[i];
        }
    }

    void Confirm()
    {
        Button button = buttons[hoveredIndex];
        if (button != null)
            button.onClick.Invoke();
    }
}
