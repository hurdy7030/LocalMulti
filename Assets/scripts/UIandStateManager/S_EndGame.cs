using UnityEngine;

public class S_EndGame : MonoBehaviour
{
    public delegate void EndGameHandler();
    public static event EndGameHandler OnEndGame;

    static bool ended;
    static S_EndGame current;

    [SerializeField] GameObject EndMenu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState()
    {
        ResetMatch();
    }

    public static void ResetMatch()
    {
        ended = false;
        OnEndGame = null;
        current = null;
        Time.timeScale = 1f;
    }

    void Awake()
    {
        current = this;
    }

    void OnDestroy()
    {
        if (current == this)
            current = null;
        Time.timeScale = 1f;
    }

    public static void End()
    {
        if (ended)
            return;

        ended = true;
        OnEndGame?.Invoke();

        if (current != null && current.EndMenu != null)
            current.EndMenu.SetActive(true); //open end menu

        Time.timeScale = 0f; //pause game
    }
}
