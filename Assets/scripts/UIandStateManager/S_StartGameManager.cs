using UnityEngine;
using UnityEngine.UI;

public class S_StartGameManager : MonoBehaviour
{
    public delegate void GameStartHandler();
    public static event GameStartHandler OnGameStart;

    public static bool GameStart { get; private set; }

    [SerializeField]
    private Button TwoPlayerButton;
    [SerializeField]
    private Button FourPlayerButton;
    [SerializeField]
    private GameObject StartUI;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState()
    {
        GameStart = false;
        OnGameStart = null;
    }

    void OnEnable()
    {
        if (TwoPlayerButton != null)
            TwoPlayerButton.onClick.AddListener(PlayerSelect);
        if (FourPlayerButton != null)
            FourPlayerButton.onClick.AddListener(PlayerSelect);
    }

    void OnDisable()
    {
        if (TwoPlayerButton != null)
            TwoPlayerButton.onClick.RemoveListener(PlayerSelect);
        if (FourPlayerButton != null)
            FourPlayerButton.onClick.RemoveListener(PlayerSelect);
    }

    void PlayerSelect()
    {
        if (GameStart)
            return;

        GameStart = true;
        OnGameStart?.Invoke();
        StartUI.SetActive(false);
    }
}
