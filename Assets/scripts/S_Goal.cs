using System.Collections;
using UnityEngine;

public class S_Goal : MonoBehaviour
{
    [SerializeField, Min(0f)]
    private float resetDelay = 1f;

    private bool pendingReset;

    //Particle System stuff
    [SerializeField] ParticleSystem scoreParticleSystem;

    private void OnCollisionEnter(Collision collision)
    {
        TryScore(GetBall(collision.rigidbody, collision.collider));
    }

    private void OnTriggerEnter(Collider other)
    {
        BallBehav ball = GetBall(other.attachedRigidbody, other);
        if (ball == null)
            return;

        TryScore(ball);
        if (scoreParticleSystem != null)
            scoreParticleSystem.Play();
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
        if (ball == null || pendingReset)
            return;

        pendingReset = true;
        StartCoroutine(ResetAfterDelay(ball));
    }

    private IEnumerator ResetAfterDelay(BallBehav ball)
    {
        yield return new WaitForSeconds(resetDelay);
        if (ball != null)
            ball.RequestReset();
        pendingReset = false;
    }
}
