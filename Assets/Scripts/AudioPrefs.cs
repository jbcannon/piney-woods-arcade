using UnityEngine;

// Shared sound settings for every game, saved between visits (PlayerPrefs).
//  - Music: volume 0..1 and mute (M key, handled by MusicManager).
//  - Sound effects: volume 0..1 and mute (N key, handled by MusicManager). Jingles count as effects.
// Game sound scripts multiply their volume by AudioPrefs.Sfx; music uses AudioPrefs.Music.
public static class AudioPrefs
{
    const string MusicVolKey = "MusicVolume", SfxVolKey = "SfxVolume";
    const string MusicMuteKey = "MusicMuted", SfxMuteKey = "SfxMuted";

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicVolKey, 1f);
        set => PlayerPrefs.SetFloat(MusicVolKey, Mathf.Clamp01(value));
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(SfxVolKey, 1f);
        set => PlayerPrefs.SetFloat(SfxVolKey, Mathf.Clamp01(value));
    }

    public static bool MusicMuted
    {
        get => PlayerPrefs.GetInt(MusicMuteKey, 0) == 1;
        set => PlayerPrefs.SetInt(MusicMuteKey, value ? 1 : 0);
    }

    public static bool SfxMuted
    {
        get => PlayerPrefs.GetInt(SfxMuteKey, 0) == 1;
        set => PlayerPrefs.SetInt(SfxMuteKey, value ? 1 : 0);
    }

    // What to multiply volumes by: 0 when muted.
    public static float Music => MusicMuted ? 0f : MusicVolume;
    public static float Sfx => SfxMuted ? 0f : SfxVolume;
}
