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

    private int litCount;
    private bool gameEnded;

    private void OnEnable()
    {
        S_EndGame.OnEndGame += StopScoring;
        GetComponent<AudioSource>().clip = scoreAudioClip;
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
        if (scoreParticleSystem != null)
            scoreParticleSystem.Play();

        if (CrowdCheerAudioClip != null)
            GetComponent<AudioSource>().PlayOneShot(CrowdCheerAudioClip);
        if (WhistlingAudioClip != null)
            GetComponent<AudioSource>().PlayOneShot(WhistlingAudioClip);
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

        if (scoreSlots != null && scoreSlots.Length > 0 && litCount >= scoreSlots.Length)
            S_EndGame.End();
    }

    private void StopScoring()
    {
        gameEnded = true;
    }

    private void LightNextScore()
    {
        if (scoreSlots == null || litCount >= scoreSlots.Length)
            return;

        Image slot = scoreSlots[litCount];
        litCount++;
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
