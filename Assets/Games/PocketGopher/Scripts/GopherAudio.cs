using UnityEngine;

// Pocket Gopher Dig: all the sound effects. Sits on the scene object next to GopherGame.
// Clips are made by Tools/audio/make_gopher_sfx.py (pg_<name>.wav in PocketGopher/Audio).
// Other scripts call GopherAudio.Play(GopherAudio.Sfx.Dig) etc. Jingles go through the
// MusicManager so the music dips under them. N mutes sound effects, M mutes music (AudioPrefs).
public class GopherAudio : MonoBehaviour
{
    public enum Sfx { Dig, Step, Dump, Kick, Bury, BreakFree, Ghost, AntWarn, AntSting,
                      RockWobble, RockFall, RockCrash, Fossil, Tuber }

    public static GopherAudio instance;

    [Range(0f, 1f)] public float effectsVolume = 0.8f;
    [Tooltip("Footsteps in open tunnels are quieter than everything else (0 = silent).")]
    [Range(0f, 1f)] public float stepVolume = 0f;   // Jeff: no walking sound

    [Header("Moving and digging")]
    public AudioClip dig;          // a scrape on every other step while digging fresh sand
    public AudioClip step;         // footfall in an open tunnel
    public AudioClip dump;         // load dumped on a mound
    [Header("Kicking")]
    public AudioClip kick;         // pitched up with each kick on the same enemy
    public AudioClip bury;         // enemy buried
    public AudioClip breakFree;    // enemy shakes the sand off
    [Header("Enemies")]
    public AudioClip ghost;        // a snake starts burrowing through sand
    public AudioClip antWarn;      // ants flash before stinging
    public AudioClip antSting;     // sting cloud
    [Header("Limestone")]
    public AudioClip rockWobble;
    public AudioClip rockFall;
    public AudioClip rockCrash;    // louder when it crushes snakes
    [Header("Pickups")]
    public AudioClip fossil;
    public AudioClip tuber;
    [Header("Jingles (over the music)")]
    public AudioClip caught;       // lose a life
    public AudioClip levelClear;   // also used for winning
    public AudioClip gameOver;

    [Header("Music (Dig Line, two layers that loop together)")]
    public AudioClip musicWork;    // bass + digging percussion: always plays
    public AudioClip musicTune;    // melody + chords: louder as the day gets lighter
    [Range(0f, 1f)] public float musicVolume = 0.5f;
    [Tooltip("Tune layer volume for each time of day: predawn, first light, dawn, sunrise, morning.")]
    public float[] tuneByTimeOfDay = { 0f, 0.3f, 0.55f, 0.8f, 1f };
    [Tooltip("How much faster the music plays while the last enemy flees.")]
    public float fleeSpeed = 1.08f;
    [Tooltip("Glow bonus round music (\"Glow Rush\"). Takes over from the dig music during the round.")]
    public AudioClip musicBonus;
    [Tooltip("How much faster the bonus music plays in the last seconds of the round.")]
    public float hurrySpeed = 1.12f;
    [Range(0f, 1f)] public float duckLevel = 0.25f;   // music level while a jingle plays

    AudioSource[] fx;              // a few sources so sounds can overlap
    int nextFx;
    AudioSource work, tune, bonus;
    float tuneTarget = 0f, speed = 1f, duckUntil;
    bool bonusOn;
    float bonusSpeed = 1f;

    void Awake()
    {
        instance = this;
        fx = new AudioSource[6];
        for (int i = 0; i < fx.Length; i++) { fx[i] = gameObject.AddComponent<AudioSource>(); fx[i].playOnAwake = false; }
        work = MakeMusicSource(musicWork);
        tune = MakeMusicSource(musicTune);
        tune.volume = 0f;
        if (musicBonus == null) Debug.LogWarning("GopherAudio: Music Bonus is empty, so the bonus round has no music of its own.");
        bonus = MakeMusicSource(musicBonus);
        bonus.volume = 0f;
    }

    AudioSource MakeMusicSource(AudioClip clip)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = false;
        return s;
    }

    void Start()
    {
        if (MusicManager.instance != null) MusicManager.instance.StopMusic();   // this game plays its own music
        double t = AudioSettings.dspTime + 0.1;                                  // start both layers on the same sample
        if (work.clip != null) work.PlayScheduled(t);
        if (tune.clip != null) tune.PlayScheduled(t);
    }

    void Update()
    {
        float duck = Time.unscaledTime < duckUntil ? duckLevel : 1f;
        float v = musicVolume * AudioPrefs.Music * duck;
        float step = Time.unscaledDeltaTime;
        float dig = bonusOn ? 0f : 1f;                   // the dig music steps aside for the bonus round
        work.volume = Mathf.MoveTowards(work.volume, v * dig, step * 2f);
        tune.volume = Mathf.MoveTowards(tune.volume, v * tuneTarget * dig, step * (bonusOn ? 2f : 0.5f));   // the tune fades in slowly
        work.pitch = tune.pitch = Mathf.MoveTowards(work.pitch, speed, step * 0.3f);
        bonus.volume = Mathf.MoveTowards(bonus.volume, bonusOn ? v : 0f, step * 2f);
        bonus.pitch = Mathf.MoveTowards(bonus.pitch, bonusSpeed, step * 0.5f);
        if (!bonusOn && bonus.isPlaying && bonus.volume <= 0f) bonus.Stop();
    }

    // Level start: 0 = predawn ... 4 = morning. Sets how loud the tune layer is.
    public static void SetTimeOfDay(int index)
    {
        if (instance == null || instance.tuneByTimeOfDay.Length == 0) return;
        instance.tuneTarget = instance.tuneByTimeOfDay[Mathf.Clamp(index, 0, instance.tuneByTimeOfDay.Length - 1)];
    }

    // Glow bonus round starts (true, from the top of the loop) or ends (false).
    public static void SetBonus(bool on)
    {
        if (instance == null || instance.bonus.clip == null) return;
        if (on && !instance.bonusOn) { instance.bonus.pitch = 1f; instance.bonus.Play(); }
        instance.bonusOn = on;
        instance.bonusSpeed = 1f;
    }

    // Last seconds of the bonus round: the music speeds up.
    public static void SetHurry(bool on)
    {
        if (instance != null) instance.bonusSpeed = on ? instance.hurrySpeed : 1f;
    }

    // The last enemy is fleeing (true) or the level moved on (false).
    public static void SetFleeing(bool on)
    {
        if (instance != null) instance.speed = on ? instance.fleeSpeed : 1f;
    }


    AudioClip Clip(Sfx s) => s switch
    {
        Sfx.Dig => dig, Sfx.Step => step, Sfx.Dump => dump, Sfx.Kick => kick, Sfx.Bury => bury,
        Sfx.BreakFree => breakFree, Sfx.Ghost => ghost, Sfx.AntWarn => antWarn, Sfx.AntSting => antSting,
        Sfx.RockWobble => rockWobble, Sfx.RockFall => rockFall, Sfx.RockCrash => rockCrash,
        Sfx.Fossil => fossil, _ => tuber,
    };

    public static void Play(Sfx s, float volume = 1f, float pitch = 1f)
    {
        if (instance == null || AudioPrefs.Sfx <= 0f) return;
        AudioClip clip = instance.Clip(s);
        if (clip == null) return;
        if (s == Sfx.Step) { volume *= instance.stepVolume; if (volume <= 0f) return; }
        AudioSource src = instance.fx[instance.nextFx];
        instance.nextFx = (instance.nextFx + 1) % instance.fx.Length;
        src.pitch = pitch;
        src.PlayOneShot(clip, volume * instance.effectsVolume * AudioPrefs.Sfx);
    }

    public enum Jingle { Caught, LevelClear, GameOver }

    public static void PlayJingle(Jingle j)
    {
        if (instance == null) return;
        AudioClip clip = j == Jingle.Caught ? instance.caught : j == Jingle.LevelClear ? instance.levelClear : instance.gameOver;
        if (clip == null) return;
        instance.duckUntil = Time.unscaledTime + clip.length;                // our music dips under it
        instance.fx[0].pitch = 1f;
        instance.fx[0].PlayOneShot(clip, instance.effectsVolume * AudioPrefs.Sfx);
    }
}
