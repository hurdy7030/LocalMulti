using UnityEngine;

public class S_LocationLimition : MonoBehaviour
{

   // [SerializeField] private Player player;
    public float limitY = 0f;

    void Update()
    {
        Vector3 location = transform.position;
        location.y = Mathf.Max(location.y, limitY);
        transform.position = location;
    }
}
