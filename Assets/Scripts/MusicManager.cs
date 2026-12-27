using UnityEngine;
using UnityEngine.SceneManagement;

// Plays background music for the whole collection.
//  - Starts itself: when the game launches (from any scene) it loads the MusicManager prefab
//    from Assets/Resources, so no scene needs a copy. It then lives across scene changes.
//  - Each scene can have its own track (Tracks list on the prefab).
//    Scenes not in the list keep whatever is playing. Reloading the same scene
//    (like Restart) does not restart the music.
//  - Fades out the old track and fades in the new one.
//  - PlaySting(clip): plays a short jingle (like game over) and dips the music under it.
//  - Dip(level): holds the music lower (1 = normal) until Dip(1). SetSpeed(x): plays it faster.
//    Both reset when a scene loads.
//  - M key mutes / unmutes music, N mutes / unmutes sound effects (AudioPrefs, remembered between visits).
//    Music plays at volume x AudioPrefs.Music; jingles count as sound effects.
public class MusicManager : MonoBehaviour
{
    [System.Serializable]
    public class SceneTrack
    {
        public string sceneName;     // e.g. MainMenu, TurtleDrift
        public AudioClip clip;
    }

    public SceneTrack[] tracks;
    [Range(0f, 1f)] public float volume = 0.5f;
    public float fadeTime = 1f;          // seconds to fade out, then in
    [Range(0f, 1f)] public float duckLevel = 0.2f;   // music level while a jingle plays

    public static MusicManager instance;

    private AudioSource source;          // music
    private AudioSource stingSource;     // jingles
    private AudioClip nextClip;
    private bool fading;
    private float duckTimer;
    private float stingDuck;             // music level under the jingle playing now
    private float dipLevel = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        MusicManager prefab = Resources.Load<MusicManager>("MusicManager");
        if (prefab != null) Instantiate(prefab).name = "MusicManager";
    }

    void Awake()
    {
        if (instance != null)        // already have one
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        source = gameObject.AddComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        source.volume = 0f;
        stingSource = gameObject.AddComponent<AudioSource>();
        stingSource.playOnAwake = false;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        dipLevel = 1f;
        source.pitch = 1f;
        PlayFor(scene.name);
    }

    void PlayFor(string sceneName)
    {
        foreach (SceneTrack t in tracks)
        {
            if (t.sceneName == sceneName && t.clip != null)
            {
                if (t.clip != source.clip) { nextClip = t.clip; fading = true; }
                return;
            }
        }
    }

    public bool IsMuted => AudioPrefs.MusicMuted;   // music only; sound effects use AudioPrefs.Sfx

    // Stops the current track, for a scene that plays its own music (Dove Hunt's is timed to its clock).
    // The next scene that has a track in the list fades it back in.
    public void StopMusic()
    {
        source.Stop();
        source.clip = null;
        fading = false;
    }

    // Short jingle over the music (music dips while it plays)
    // duck: music level under this jingle (leave it out to use Duck Level).
    public void PlaySting(AudioClip clip, float stingVolume = 0.8f, float duck = -1f)
    {
        if (clip == null) return;
        stingSource.PlayOneShot(clip, stingVolume * AudioPrefs.Sfx);
        duckTimer = clip.length;
        stingDuck = duck < 0f ? duckLevel : duck;
    }

    // Holds the music at this share of its volume (1 = normal), e.g. while a hawk circles.
    public void Dip(float level)
    {
        dipLevel = Mathf.Clamp01(level);
    }

    // Plays the music faster (1 = normal). Pitch goes up with it, a little is fine.
    public void SetSpeed(float speed)
    {
        source.pitch = speed;
    }

    void Update()
    {
        if (GameKeys.Pressed(GameKeys.Mute)) AudioPrefs.MusicMuted = !AudioPrefs.MusicMuted;
        if (GameKeys.Pressed(GameKeys.MuteSfx)) AudioPrefs.SfxMuted = !AudioPrefs.SfxMuted;

        duckTimer -= Time.unscaledDeltaTime;
        float target = (duckTimer > 0f ? volume * stingDuck : volume) * dipLevel * AudioPrefs.Music;
        float step = volume / Mathf.Max(0.01f, fadeTime) * Time.unscaledDeltaTime;

        if (fading)
        {
            // fade out the old track, then swap and fade in
            source.volume = Mathf.MoveTowards(source.volume, 0f, step);
            if (source.volume <= 0f || !source.isPlaying)
            {
                source.clip = nextClip;
                source.Play();
                fading = false;
            }
        }
        else
        {
            // quick dip for jingles, normal speed otherwise
            float speed = duckTimer > 0f ? step * 4f : step;
            source.volume = Mathf.MoveTowards(source.volume, target, speed);
        }
    }
}
