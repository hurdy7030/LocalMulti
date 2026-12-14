using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class S_Rematch : MonoBehaviour
{

/*
    [SerializeField]
    private GameObject EndUI;

    [Header("StartUI Pages")]
    [SerializeField]
    private GameObject TotalStartUI;
    [SerializeField]
    private GameObject GameStartUI;
    [SerializeField]
    private GameObject PlayerSelectionUI;
    [SerializeField]
    private GameObject ScoreUI;
*/

    [SerializeField]
    private Button RematchButton;


    void OnEnable()
    {
        if (RematchButton != null)
            RematchButton.onClick.AddListener(Rematch);
    }

    void OnDisable()
    {
        if (RematchButton != null)
            RematchButton.onClick.RemoveListener(Rematch);
    }

    void Rematch()
    {
        Time.timeScale = 1f;
        S_StartGameManager.ResetMatch();
        S_EndGame.ResetMatch();
        S_PlayerDam.ResetMatch();
        S_Goal.ResetMatch();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

/*
    void StartInitialize()
    {
        if (TotalStartUI != null)
            TotalStartUI.SetActive(true);
            GameStartUI.SetActive(true);
            PlayerSelectionUI.SetActive(false);
            ScoreUI.SetActive(false);
    }
*/
}

