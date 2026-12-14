using UnityEngine;

public class S_WhoWin : MonoBehaviour
{
    [SerializeField] private GameObject BlueWinUI;
    [SerializeField] private GameObject RedWinUI;

    void OnEnable()
    {
        S_EndGame.OnEndGame += ShowWinner;
        ShowWinner();
    }

    void OnDisable()
    {
        S_EndGame.OnEndGame -= ShowWinner;
    }

    void ShowWinner()
    {
        int blue = S_Goal.BlueTeamlitCount;
        int red = S_Goal.RedTeamlitCount;

        if (BlueWinUI != null)
            BlueWinUI.SetActive(blue > red);
        if (RedWinUI != null)
            RedWinUI.SetActive(red > blue);
    }
}
