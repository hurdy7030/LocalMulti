using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class S_PlayOnStart : MonoBehaviour
{
    [SerializeField]
    private AudioClip whistle;
    [SerializeField]
    private AudioClip crowd;

    AudioSource source;
    Coroutine playback;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.Stop();
    }

    void OnEnable()
    {
        S_StartGameManager.OnGameStart += Play;
        if (S_StartGameManager.GameStart)
            Play();
    }

    void OnDisable()
    {
        S_StartGameManager.OnGameStart -= Play;
        if (playback != null)
        {
            StopCoroutine(playback);
            playback = null;
        }
    }

    void Play()
    {
        if (playback != null)
            StopCoroutine(playback);

        playback = StartCoroutine(PlayWhistleThenCrowd());
    }

    IEnumerator PlayWhistleThenCrowd()
    {
        if (source == null)
            yield break;

        if (whistle != null)
        {
            source.loop = false;
            source.clip = whistle;
            source.Play();
            yield return null;
            while (source.isPlaying)
                yield return null;
        }

        if (crowd != null)
        {
            source.loop = true;
            source.clip = crowd;
            source.Play();
        }

        playback = null;
    }
}
