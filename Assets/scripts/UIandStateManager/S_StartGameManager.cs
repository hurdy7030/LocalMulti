using UnityEngine;

public class S_StartGameManager : MonoBehaviour
{
    public delegate void GameStartHandler();
    public static event GameStartHandler OnGameStart;
    public static event GameStartHandler OnTwoPlayer;
    public static event GameStartHandler OnFourPlayer;

    public static bool GameStart { get; private set; }
    public static bool TwoPlayer { get; private set; }
    public static bool FourPlayer { get; private set; }

    [SerializeField]
    private GameObject StartUI;
    [SerializeField]
    private GameObject ScoreUI;

    static S_StartGameManager current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState()
    {
        ResetMatch();
    }

    public static void ResetMatch()
    {
        GameStart = false;
        TwoPlayer = false;
        FourPlayer = false;
        OnGameStart = null;
        OnTwoPlayer = null;
        OnFourPlayer = null;
        current = null;
    }

    void Awake()
    {
        current = this;
    }

    void OnDestroy()
    {
        if (current == this)
            current = null;
    }

    public static void SetTwoPlayer()
    {
        if (GameStart)
            return;

        TwoPlayer = true;
        FourPlayer = false;
        OnTwoPlayer?.Invoke();
        BeginGame();
    }

    public static void SetFourPlayer()
    {
        if (GameStart)
            return;

        FourPlayer = true;
        TwoPlayer = false;
        OnFourPlayer?.Invoke();
        BeginGame();
    }

    static void BeginGame()
    {
        GameStart = true; 
        OnGameStart?.Invoke();
        if (current != null && current.StartUI != null)
            current.StartUI.SetActive(false);
        if (current != null && current.ScoreUI != null)
            current.ScoreUI.SetActive(true);
    }
}
