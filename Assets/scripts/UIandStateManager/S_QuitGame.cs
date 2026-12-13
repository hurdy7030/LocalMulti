using UnityEngine;
using UnityEngine.UI;

public class S_QuitGame : MonoBehaviour
{

    [SerializeField] private Button quitButton;

    private void Awake()
    {
        quitButton.onClick.AddListener(QuitGame);
    }

    private void QuitGame()
    {
        Application.Quit();
        
        Time.timeScale = 0;
        quitButton.onClick.RemoveListener(QuitGame);
    }
}
