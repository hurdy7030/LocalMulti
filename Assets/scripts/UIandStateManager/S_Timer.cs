using TMPro;
using UnityEngine;

public class S_Timer : MonoBehaviour
{
    [SerializeField] TMP_Text timerText;

    [SerializeField, Min(0)]
    int duration = 90;

    float remaining;
    int shownSeconds = -1;
    bool running;

    void OnEnable()
    {
        S_EndGame.OnEndGame += Stop;
        S_StartGameManager.OnGameStart += Begin;
    }

    void OnDisable()
    {
        S_EndGame.OnEndGame -= Stop;
        S_StartGameManager.OnGameStart -= Begin;
    }

    void Start()
    {
        if (timerText == null)
            timerText = GetComponentInChildren<TMP_Text>();

        remaining = duration;
        running = false;
        ShowTime();
        if (S_StartGameManager.GameStart)
            Begin();
    }

    void Update()
    {
        if (!running)
            return;

        remaining -= Time.deltaTime;
        if (remaining <= 0f)
        {
            remaining = 0f;
            running = false;
            ShowTime();
            S_EndGame.End();
            return;
        }

        ShowTime();
    }

    void Begin()
    {
        if (!S_StartGameManager.GameStart)
            return;

        running = remaining > 0f;
    }

    void Stop()
    {
        running = false;
    }

    void ShowTime()
    {
        int seconds = Mathf.CeilToInt(remaining); // Convert the remaining time to the nearest integer
        if (timerText == null || seconds == shownSeconds)
            return;

        shownSeconds = seconds; // stop showing the same time
        timerText.text = seconds.ToString(); // Update the text to show the remaining time
    }
}
