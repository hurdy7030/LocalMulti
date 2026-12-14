using UnityEngine;

[DefaultExecutionOrder(50)]
public class S_CameraMovement : MonoBehaviour
{
    [Header("Camera Movement")]
    [SerializeField] private Transform Top;
    [SerializeField] private Transform Bottom;
    [SerializeField] private Camera Camera;
    [SerializeField] private GameObject StartUI;

    [SerializeField, Min(0.01f)]
    private float moveDuration = 1.5f;

    bool movingToBottom;
    bool arrived;
    float moveTime;
    Vector3 moveFromPosition;
    Quaternion moveFromRotation;

    void LateUpdate()
    {
        if (Camera == null || Top == null || Bottom == null || StartUI == null)
            return;

        if (StartUI.activeSelf)
        {
            movingToBottom = false;
            arrived = false;
            Camera.transform.SetPositionAndRotation(Top.position, Top.rotation);
            return;
        }

        if (arrived)
            return;

        if (!movingToBottom)
            BeginMove();

        moveTime += Time.deltaTime;
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(moveTime / moveDuration));
        Camera.transform.SetPositionAndRotation(
            Vector3.Lerp(moveFromPosition, Bottom.position, t),
            Quaternion.Slerp(moveFromRotation, Bottom.rotation, t));

        if (t >= 1f)
            arrived = true;
    }

    void BeginMove()
    {
        movingToBottom = true;
        moveTime = 0f;
        moveFromPosition = Camera.transform.position;
        moveFromRotation = Camera.transform.rotation;

        if (Camera.TryGetComponent(out CameraFollow follow))
            follow.SetBasePosition(Bottom.position);
    }
}
