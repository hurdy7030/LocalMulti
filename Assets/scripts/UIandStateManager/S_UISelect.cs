using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class S_UISelect : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField]
    private Button BeforeStartButton;
    [SerializeField]
    private Button BeforeEndButton;
    [SerializeField]
    private Button AfterStartButton;
    [SerializeField]
    private Button AfterEndButton;
    [SerializeField]
    private Button TwoPlayerButton;
    [SerializeField]
    private Button FourPlayerButton;

    [Header("UIPages")]
    [SerializeField]
    private GameObject PlayerSelectionUI;
    [SerializeField]
    private GameObject StartUI;
    
    [SerializeField, Range(0.2f, 1f)]
    private float hoverDarken = 0.55f;

    [SerializeField, Range(0.2f, 0.9f)]
    private float stickThreshold = 0.5f;

    Button[] pair;
    ColorBlock[] baseColors;
    bool hoveringEnd;
    bool gameStarted;
    bool matchEnded;
    bool choosingPlayers;
    bool stickUpHeld;
    bool stickDownHeld;

    void OnEnable()
    {
        S_StartGameManager.OnGameStart += HandleGameStart;
        S_EndGame.OnEndGame += HandleEndGame;
        if (BeforeStartButton != null)
            BeforeStartButton.onClick.AddListener(OpenPlayerButtons);
        if (TwoPlayerButton != null)
            TwoPlayerButton.onClick.AddListener(S_StartGameManager.SetTwoPlayer);
        if (FourPlayerButton != null)
            FourPlayerButton.onClick.AddListener(S_StartGameManager.SetFourPlayer);
        gameStarted = S_StartGameManager.GameStart;
        matchEnded = false;
        choosingPlayers = false;
        SetPair();
    }

    void OnDisable()
    {
        S_StartGameManager.OnGameStart -= HandleGameStart;
        S_EndGame.OnEndGame -= HandleEndGame;
        if (BeforeStartButton != null)
            BeforeStartButton.onClick.RemoveListener(OpenPlayerButtons);
        if (TwoPlayerButton != null)
            TwoPlayerButton.onClick.RemoveListener(S_StartGameManager.SetTwoPlayer);
        if (FourPlayerButton != null)
            FourPlayerButton.onClick.RemoveListener(S_StartGameManager.SetFourPlayer);
        RestoreColors();
    }

    void HandleGameStart()
    {
        gameStarted = true;
        SetPair();
    }

    void HandleEndGame()
    {
        matchEnded = true;
        SetPair();
    }

    void OpenPlayerButtons()
    {
        PlayerSelectionUI.SetActive(true);
        StartUI.SetActive(false);
        SetButtonActive(BeforeStartButton, false);
        SetButtonActive(BeforeEndButton, false);
        choosingPlayers = true;
        SetPair();
    }

    static void SetButtonActive(Button button, bool active)
    {
        if (button != null)
            button.gameObject.SetActive(active);
    }

    void SetPair()
    {
        RestoreColors();

        if (gameStarted && !matchEnded)
        {
            pair = null;
            return;
        }

        if (gameStarted) pair = new[] { AfterStartButton, AfterEndButton };

        else 
        if (choosingPlayers) pair = new[] { TwoPlayerButton, FourPlayerButton };

        else pair = new[] { BeforeStartButton, BeforeEndButton };

        baseColors = new ColorBlock[pair.Length];
        for (int i = 0; i < pair.Length; i++)
        {
            if (pair[i] != null)
                baseColors[i] = pair[i].colors;
        }

        ShowHover(false);
    }

    void Update()
    {
        if (pair == null)
            return;

        bool toggle = false;
        bool confirm = false;
        bool stickUp = false;
        bool stickDown = false;

        foreach (Gamepad pad in Gamepad.all)
        {
            if (pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame)
                toggle = true;

            float stickY = pad.leftStick.ReadValue().y;
            if (stickY >= stickThreshold)
                stickUp = true;
            else if (stickY <= -stickThreshold)
                stickDown = true;

            if (pad.buttonSouth.wasPressedThisFrame)
                confirm = true;
        }

        if ((stickUp && !stickUpHeld) || (stickDown && !stickDownHeld))
            toggle = true;

        stickUpHeld = stickUp;
        stickDownHeld = stickDown;

        if (toggle)
            ShowHover(!hoveringEnd);

        if (confirm)
            Confirm();
    }

    void ShowHover(bool end)
    {
        if (pair == null || pair.Length == 0)
            return;

        hoveringEnd = end;
        int hoveredIndex = end ? 1 : 0;

        for (int i = 0; i < pair.Length; i++)
        {
            Button button = pair[i];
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
        if (pair == null)
            return;

        for (int i = 0; i < pair.Length; i++)
        {
            if (pair[i] != null)
                pair[i].colors = baseColors[i];
        }
    }

    void Confirm()
    {
        int index = hoveringEnd ? 1 : 0;
        if (index >= pair.Length)
            return;

        Button button = pair[index];
        if (button != null)
            button.onClick.Invoke();
    }
}
