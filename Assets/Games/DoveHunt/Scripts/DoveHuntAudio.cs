using System.Collections;
using UnityEngine;

// All Dove Hunt sound in one place:
//  - Effects: other scripts call DoveHuntAudio.Instance?.Shot(), Pump(), ShellIn(), etc.
//  - Music: "Sunflower Field" is 2:30 long and timed to the clock, so it starts with the round
//    and is not looped. The menu music is stopped while Dove Hunt plays its own.
//  - Stings: "Tally-ho" horn at the start, a flourish when the bag is full (music dips under them).
//  - Ambience: a breeze loop, plus each group (crickets, quail, doves) calling at random times,
//    from a random side, at a random volume and pitch, so no two rounds sound the same.
//    Each group is busier in the dark or in the light (follows the clock, like the sunrise).
//    Last Sky stops a group for good: crickets only sing in the first two skies.
// Pausing (Esc/P) pauses the music too, unlike the other games, so it stays in step with the clock.
// Shared settings (AudioPrefs): M mutes this music, N mutes the sound effects, ambience and stings.
public class DoveHuntAudio : MonoBehaviour
{
    public static DoveHuntAudio Instance;

    [System.Serializable]
    public class AmbienceGroup
    {
        public string name;
        public AudioClip[] clips;
        public float minGap = 10f;                       // seconds between calls
        public float maxGap = 25f;
        [Range(0f, 1f)] public float volume = 0.4f;
        [Range(0f, 1f)] public float darkActivity = 1f;  // chance to call at the start (predawn)
        [Range(0f, 1f)] public float lightActivity = 1f; // chance to call at the end (morning)
        [Range(0, 4)] public int lastSky = 4;            // quiet once the sky is past this: 0 predawn, 1 first light, 2 sunrise, 3 golden, 4 morning
        [System.NonSerialized] public float nextTime;
    }

    [Header("Effects")]
    public AudioClip blast;
    public AudioClip pump;
    public AudioClip shellIn;
    public AudioClip empty;
    public AudioClip thud;
    public AudioClip pickup;
    public AudioClip powerup;            // 20 gauge score bonus
    public AudioClip[] steps;
    [Range(0f, 1f)] public float effectsVolume = 0.8f;
    [Range(0f, 1f)] public float stepVolume = 0.2f;
    public float pumpDelay = 0.2f;                       // pump this long after each shot

    [Header("Music (2:30, timed to the clock)")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.5f;   // same as every game (see Tools/audio/match_loudness.py)
    public float musicFadeOut = 1.5f;
    public AudioClip stingStart;
    public AudioClip stingBag;
    [Range(0f, 1f)] public float stingVolume = 0.7f;
    [Range(0f, 1f)] public float duckLevel = 0.3f;      // music level while a sting plays

    [Header("Ambience")]
    public AudioClip breeze;
    [Range(0f, 1f)] public float breezeVolume = 0.25f;
    public AmbienceGroup[] groups;

    private AudioSource[] fx;
    private int nextFx;
    private AudioSource[] amb;
    private int nextAmb;
    private AudioSource musicSource, stingSource, breezeSource;
    private float duckUntil;
    private bool musicFading;

    private bool Muted => AudioPrefs.MusicMuted;      // this game plays its own music
    private static float Sfx => AudioPrefs.Sfx;       // shared sound effects volume

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        fx = MakeSources(8);
        amb = MakeSources(4);
        musicSource = MakeSources(1)[0];
        stingSource = MakeSources(1)[0];
        breezeSource = MakeSources(1)[0];
    }

    private AudioSource[] MakeSources(int count)
    {
        AudioSource[] list = new AudioSource[count];
        for (int i = 0; i < count; i++)
        {
            list[i] = gameObject.AddComponent<AudioSource>();
            list[i].playOnAwake = false;
        }
        return list;
    }

    private void Start()
    {
        MusicManager.instance?.StopMusic();             // Dove Hunt plays its own music

        if (breeze != null)
        {
            breezeSource.clip = breeze;
            breezeSource.loop = true;
            breezeSource.volume = breezeVolume * Sfx;
            breezeSource.Play();
        }
        foreach (AmbienceGroup g in groups)
            g.nextTime = Time.unscaledTime + Random.Range(0.5f, g.maxGap * 0.5f);

        StartCoroutine(StartRound());
    }

    // Music and the start sting wait for the ready card, so the music stays in step with the clock
    private IEnumerator StartRound()
    {
        yield return null;
        while (FieldNoteCard.IsOpen) yield return null;
        if (music != null)
        {
            musicSource.clip = music;
            musicSource.loop = false;
            musicSource.volume = musicVolume * AudioPrefs.Music;
            musicSource.Play();
        }
        PlaySting(stingStart);
    }

    private void Update()
    {
        // music level: muted, dipped under a sting, fading at the end, or normal
        if (!musicFading)
        {
            float target = (Time.unscaledTime < duckUntil ? musicVolume * duckLevel : musicVolume) * AudioPrefs.Music;
            musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, Time.unscaledDeltaTime * 2f);
        }
        UpdateAmbience();
    }

    // -- Effects -------------------------------------------------------
    public void Shot() => Play(blast, 1f, 0.04f);
    public void Pump() => Play(pump, 0.8f, 0.03f);
    public void ShellIn() => Play(shellIn, 0.7f, 0.05f);
    public void Empty() => Play(empty, 0.7f, 0.03f);
    public void Thud() => Play(thud, 0.6f, 0.1f);
    public void Pickup() => Play(pickup, 0.6f, 0f);
    public void PowerUp() => Play(powerup, 0.8f, 0f);

    public void Step()
    {
        if (steps == null || steps.Length == 0) return;
        Play(steps[Random.Range(0, steps.Length)], stepVolume / Mathf.Max(0.01f, effectsVolume), 0.08f);
    }

    public void PumpAfterShot() => StartCoroutine(PlayLater(pump, pumpDelay, 0.8f));

    private IEnumerator PlayLater(AudioClip clip, float delay, float vol)
    {
        yield return new WaitForSeconds(delay);
        Play(clip, vol, 0.03f);
    }

    // Reload: one shell-in sound per shell, spread over the reload time, then a pump
    public void Reload(int shells, float secondsPerShell)
    {
        StartCoroutine(ReloadSounds(shells, secondsPerShell));
    }

    private IEnumerator ReloadSounds(int shells, float secondsPerShell)
    {
        for (int i = 0; i < shells; i++)
        {
            yield return new WaitForSeconds(secondsPerShell * (i == 0 ? 0.5f : 1f));
            ShellIn();
        }
        yield return new WaitForSeconds(secondsPerShell * 0.4f);
        Pump();
    }

    private void Play(AudioClip clip, float vol, float pitchJitter)
    {
        if (clip == null) return;
        AudioSource s = fx[nextFx];
        nextFx = (nextFx + 1) % fx.Length;
        s.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        s.panStereo = 0f;
        s.PlayOneShot(clip, vol * effectsVolume * Sfx);
    }

    // -- Music and stings ---------------------------------------------
    private void PlaySting(AudioClip clip)
    {
        if (clip == null) return;
        stingSource.PlayOneShot(clip, stingVolume * Sfx);
        duckUntil = Time.unscaledTime + clip.length;
    }

    // Called by GameOverManager: music fades out, and the flourish plays if the bag is full
    public void RoundOver(bool bagFull)
    {
        if (bagFull) PlaySting(stingBag);
        StartCoroutine(FadeMusic());
    }

    private IEnumerator FadeMusic()
    {
        musicFading = true;
        float start = musicSource.volume;
        for (float t = 0f; t < musicFadeOut; t += Time.deltaTime)
        {
            musicSource.volume = Mathf.Lerp(start, 0f, t / musicFadeOut);
            yield return null;
        }
        musicSource.Stop();
    }

    // -- Ambience ------------------------------------------------------
    private void UpdateAmbience()
    {
        float light = DoveHuntScoreManager.Instance != null ? DoveHuntScoreManager.Instance.GetClockProgress() : 0f;
        int sky = SunriseManager.Instance != null ? SunriseManager.Instance.CurrentPhase : 0;
        foreach (AmbienceGroup g in groups)
        {
            if (sky > g.lastSky) continue;
            // paused: push each call back so they don't all sound at once afterwards
            if (AudioListener.pause) { g.nextTime += Time.unscaledDeltaTime; continue; }

            // unscaled time: the field keeps sounding while the ready card pauses the game
            if (Time.unscaledTime < g.nextTime || g.clips == null || g.clips.Length == 0) continue;
            g.nextTime = Time.unscaledTime + Random.Range(g.minGap, g.maxGap);

            float chance = Mathf.Lerp(g.darkActivity, g.lightActivity, light);
            if (Random.value > chance) continue;                  // this group is quiet right now

            AudioSource s = amb[nextAmb];
            nextAmb = (nextAmb + 1) % amb.Length;
            s.pitch = Random.Range(0.96f, 1.04f);
            s.panStereo = Random.Range(-0.8f, 0.8f);
            s.PlayOneShot(g.clips[Random.Range(0, g.clips.Length)], g.volume * Random.Range(0.6f, 1f) * Sfx);
        }
    }
}
