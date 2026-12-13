using UnityEngine;
using UnityEngine.UI;

namespace LocalMulti.UnusedCopy
{
public class S_StartGameManager : MonoBehaviour
{
    public delegate void GameStartHandler();
    public static event GameStartHandler OnGameStart;

    public static bool GameStart { get; private set; }

    [SerializeField]
    private Button startButton;
    [SerializeField]
    private Button endButton;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState()
    {
        GameStart = false;
        OnGameStart = null;
    }

    void OnEnable()
    {
        if (startButton != null)
            startButton.onClick.AddListener(PlayerSelect);
    }

    void OnDisable()
    {
        if (startButton != null)
            startButton.onClick.RemoveListener(PlayerSelect);
    }

    void PlayerSelect()
    {
        if (GameStart)
            return;

        GameStart = true;
        OnGameStart?.Invoke();
    }
}
}
