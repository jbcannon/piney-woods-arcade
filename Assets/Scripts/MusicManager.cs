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
//  - M key mutes / unmutes (remembered between visits).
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
    private bool muted;
    private float duckTimer;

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
        muted = PlayerPrefs.GetInt("MusicMuted", 0) == 1;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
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

    public bool IsMuted => muted;

    // Stops the current track, for a scene that plays its own music (Dove Hunt's is timed to its clock).
    // The next scene that has a track in the list fades it back in.
    public void StopMusic()
    {
        source.Stop();
        source.clip = null;
        fading = false;
    }

    // Short jingle over the music (music dips while it plays)
    public void PlaySting(AudioClip clip, float stingVolume = 0.8f)
    {
        if (clip == null) return;
        stingSource.PlayOneShot(clip, muted ? 0f : stingVolume);
        duckTimer = clip.length;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            muted = !muted;
            PlayerPrefs.SetInt("MusicMuted", muted ? 1 : 0);
        }

        duckTimer -= Time.unscaledDeltaTime;
        float target = muted ? 0f : (duckTimer > 0f ? volume * duckLevel : volume);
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
