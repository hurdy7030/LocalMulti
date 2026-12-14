using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class S_Goal : MonoBehaviour
{
    [SerializeField, Min(0f)]
    private float resetDelay = 1f;

    private bool pendingReset;

    //Particle System stuff
    [SerializeField] ParticleSystem scoreParticleSystem;

    [SerializeField] Image[] scoreSlots;
    [SerializeField] Sprite filledScoreSprite;
    [SerializeField] Color litColor = Color.white;

    [SerializeField] AudioClip CrowdCheerAudioClip;
    [SerializeField] AudioClip WhistlingAudioClip;

    enum TeamSide
    {
        Red,
        Blue
    }

    [SerializeField]
    TeamSide scoringSide = TeamSide.Red;

    public static int BlueTeamlitCount { get; private set; }
    public static int RedTeamlitCount { get; private set; }
    private bool gameEnded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState()
    {
        ResetMatch();
    }

    public static void ResetMatch()
    {
        BlueTeamlitCount = 0;
        RedTeamlitCount = 0;
    }

    static int CountFor(TeamSide side)
    {
        return side == TeamSide.Blue ? BlueTeamlitCount : RedTeamlitCount;
    }

    static void AddScore(TeamSide side)
    {
        if (side == TeamSide.Blue)
            BlueTeamlitCount++;
        else
            RedTeamlitCount++;
    }

    private void OnEnable()
    {
        S_EndGame.OnEndGame += StopScoring;
        GetComponent<AudioSource>();
    }

    private void OnDisable()
    {
        S_EndGame.OnEndGame -= StopScoring;
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryScore(GetBall(collision.rigidbody, collision.collider));
    }

    private void OnTriggerEnter(Collider other)
    {
        BallBehav ball = GetBall(other.attachedRigidbody, other);
        if (ball == null || gameEnded)
            return;

        TryScore(ball);
        if (scoreParticleSystem != null) scoreParticleSystem.Play();

        if (CrowdCheerAudioClip != null) GetComponent<AudioSource>().PlayOneShot(CrowdCheerAudioClip, 0.75f);
        if (WhistlingAudioClip != null) GetComponent<AudioSource>().PlayOneShot(WhistlingAudioClip, 1f);
    }

    private static BallBehav GetBall(Rigidbody rigidbody, Component collider)
    {
        if (rigidbody != null)
        {
            BallBehav fromBody = rigidbody.GetComponent<BallBehav>();
            if (fromBody != null)
                return fromBody;
        }

        return collider != null ? collider.GetComponentInParent<BallBehav>() : null;
    }

    private void TryScore(BallBehav ball)
    {
        if (ball == null || pendingReset || gameEnded)
            return;

        LightNextScore();
        pendingReset = true;
        StartCoroutine(ResetAfterDelay(ball));

        if (scoreSlots != null && scoreSlots.Length > 0 && CountFor(scoringSide) >= scoreSlots.Length)
            S_EndGame.End();
    }

    private void StopScoring()
    {
        gameEnded = true;
    }

    private void LightNextScore()
    {
        int count = CountFor(scoringSide);
        if (scoreSlots == null || count >= scoreSlots.Length)
            return;

        Image slot = scoreSlots[count];
        AddScore(scoringSide);
        if (slot == null)
            return;

        slot.color = litColor;
        if (filledScoreSprite != null)
            slot.sprite = filledScoreSprite;
    }

    private IEnumerator ResetAfterDelay(BallBehav ball)
    {
        yield return new WaitForSeconds(resetDelay);
        if (ball != null)
            ball.RequestReset();
        pendingReset = false;
    }
}
