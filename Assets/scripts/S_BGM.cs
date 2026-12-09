using UnityEngine;

public class S_BGM : MonoBehaviour
{
    [SerializeField] AudioClip WaitingBGM;
    [SerializeField] float waitingVolume = 1f;
    [SerializeField] AudioClip PlayingBGM;
    [SerializeField] float playingVolume = 1f;
    [SerializeField] GameObject startMenu;

    AudioSource source;
    bool menuActive;
    float waitingTime;
    float playingTime;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        if (source == null)
            return;

        source.playOnAwake = false;
        source.loop = true;
    }

    void OnValidate()
    {
        if (source == null)
            source = GetComponent<AudioSource>();

        ApplyVolume();
    }

    void Start()
    {
        menuActive = IsMenuActive();
        PlayForMenu(menuActive);
    }

    void Update()
    {
        bool active = IsMenuActive();
        if (active == menuActive)
            return;

        menuActive = active;
        PlayForMenu(active);
    }

    bool IsMenuActive()
    {
        return startMenu != null && startMenu.activeSelf;
    }

    void PlayForMenu(bool waiting)
    {
        if (source == null)
            return;

        AudioClip clip = waiting ? WaitingBGM : PlayingBGM;
        if (clip == null)
            return;

        if (source.clip == WaitingBGM)
            waitingTime = source.time;
        else if (source.clip == PlayingBGM)
            playingTime = source.time;

        source.clip = clip;
        source.Play();
        source.time = waiting ? waitingTime : playingTime;
        ApplyVolume();
    }

    void ApplyVolume()
    {
        if (source == null)
            return;

        if (source.clip == PlayingBGM)
            source.volume = playingVolume;
        else if (source.clip == WaitingBGM)
            source.volume = waitingVolume;
    }
}
