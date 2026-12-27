using UnityEngine;

// Turtle Drift sound effects. TurtleController calls these.
//  Swim():  flipper swish every stroke, and sometimes a bubble "bloop"
//  Fart():  the quick "pft"
//  Crash(): soft bonk; on the last life, the game over jingle too (music dips under it)
public class TurtleSounds : MonoBehaviour
{
    public AudioClip swish;
    public AudioClip[] bubbles;
    public AudioClip fart;
    public AudioClip bonk;
    public AudioClip death;

    [Header("Volumes")]
    [Range(0f, 1f)] public float swishVolume = 0.35f;
    [Range(0f, 1f)] public float bubbleVolume = 0.4f;
    [Range(0f, 1f)] public float fartVolume = 0.6f;
    [Range(0f, 1f)] public float bonkVolume = 0.7f;
    [Range(0f, 1f)] public float deathVolume = 0.8f;

    [Header("Variety")]
    [Range(0f, 1f)] public float bubbleChance = 0.35f;   // bubble sound on about 1 in 3 strokes
    public float pitchVariation = 0.08f;                 // small random pitch change so repeats don't sound identical

    private AudioSource source;

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
    }

    void Play(AudioClip clip, float volume)
    {
        if (clip == null) return;
        source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        source.PlayOneShot(clip, volume * AudioPrefs.Sfx);
    }

    public void Swim()
    {
        Play(swish, swishVolume);
        if (bubbles != null && bubbles.Length > 0 && Random.value < bubbleChance)
            Play(bubbles[Random.Range(0, bubbles.Length)], bubbleVolume);
    }

    public void Fart()
    {
        Play(fart, fartVolume);
    }

    // finalDeath = last life gone; only then play the game over jingle
    public void Crash(bool hitKelp, bool finalDeath)
    {
        if (hitKelp || !finalDeath) Play(bonk, bonkVolume);
        if (!finalDeath) return;

        if (MusicManager.instance != null) MusicManager.instance.PlaySting(death, deathVolume);
        else Play(death, deathVolume);
    }
}
