using UnityEngine;
using UnityEngine.UI;

public class S_Rematch : MonoBehaviour
{

    [SerializeField]
    private GameObject EndUI;
    [SerializeField]
    private GameObject StartUI;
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
        if (EndUI != null)
            EndUI.SetActive(false);
        if (StartUI != null)
            StartUI.SetActive(true);
    }
}
