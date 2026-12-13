using UnityEngine;

public class S_PlayerModeLocation : MonoBehaviour
{

    [SerializeField]
    private GameObject Player01;
    [SerializeField]
    private GameObject Player02;
    [SerializeField]
    private GameObject Player03;
    [SerializeField]
    private GameObject Player04;

    [SerializeField]
    private GameObject Player01_2PL_Location;
    [SerializeField]
    private GameObject Player02_2PL_Location;
    [SerializeField]
    private GameObject Player01_4PL_Location;
    [SerializeField]
    private GameObject Player02_4PL_Location;
    [SerializeField]
    private GameObject Player03_4PL_Location;
    [SerializeField]
    private GameObject Player04_4PL_Location;

    void OnEnable()
    {
        S_StartGameManager.OnTwoPlayer += ApplyTwoPlayerLocations;
        S_StartGameManager.OnFourPlayer += ApplyFourPlayerLocations;

        if (S_StartGameManager.TwoPlayer)
            ApplyTwoPlayerLocations();
        else if (S_StartGameManager.FourPlayer)
            ApplyFourPlayerLocations();
    }

    void OnDisable()
    {
        S_StartGameManager.OnTwoPlayer -= ApplyTwoPlayerLocations;
        S_StartGameManager.OnFourPlayer -= ApplyFourPlayerLocations;
    }

    void ApplyTwoPlayerLocations()
    {
        MoveTo(Player01, Player01_2PL_Location);
        MoveTo(Player02, Player02_2PL_Location);
    }

    void ApplyFourPlayerLocations()
    {
        MoveTo(Player01, Player01_4PL_Location);
        MoveTo(Player02, Player02_4PL_Location);
        MoveTo(Player03, Player03_4PL_Location);
        MoveTo(Player04, Player04_4PL_Location);
    }

    static void MoveTo(GameObject player, GameObject location)
    {
        if (player == null || location == null)
            return;

        Transform point = location.transform;
        player.transform.SetPositionAndRotation(point.position, point.rotation);

        Rigidbody body = player.GetComponent<Rigidbody>();
        if (body == null)
            return;

        body.position = point.position;
        body.rotation = point.rotation;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }
}
