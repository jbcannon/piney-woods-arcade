using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DC = DeerController.DeerClass;
using View = DeerSheets.View;

// Bolt-action rifle. Left-click while scoped fires at the reticle center (wobble and all).
// Hit test uses the deer's real pixels, so shooting over a back or between the legs misses.
// Kill or wound:
//   broadside or quartering away, in the vitals  -> clean kill (drops)
//   quartering toward                            -> kill only dead center on the vitals
//   facing you or facing away                    -> wound (bad angle)
//   anywhere else on the deer                    -> wound (runs off, lost)
// Every shot spooks nearby deer and adds pressure to the plot.
// ScopeController adds this at start; Shots and OnShot are for scoring (Phase 6).
public class DeerRifle : MonoBehaviour
{
    public enum Result { Miss, Kill, Wound }

    public struct Shot
    {
        public Result result;
        public DC deerClass;       // what was actually hit (unused on a miss)
        public string reason;
    }

    [Header("References (set by ScopeController)")]
    public ScopeController scope;
    public TMP_FontAsset font;

    [Header("Rifle")]
    public float boltTime = 1.3f;          // seconds before the next shot
    public float recoil = 260f;            // scope jump, canvas pixels
    public float shotVolume = 0.6f;

    [Header("Vitals (sprite pixels at body size 1)")]
    public float vitalRadius = 4.5f;       // heart-lung zone behind the front shoulder
    public float towardTightness = 0.6f;   // quartering toward: must hit this fraction of the radius

    [Header("Spooking")]
    public float spookRange = 30f;         // meters: deer this close to the shot always bolt

    public readonly List<Shot> Shots = new List<Shot>();
    public event System.Action<Shot> OnShot;

    float boltTimer;
    AudioSource audioSrc;
    AudioClip shotClip, boltClip;
    TextMeshProUGUI message;
    float messageTimer;
    DeerSpawner spawner;

    void Start()
    {
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        shotClip = MakeShot();
        boltClip = MakeBolt();
        spawner = FindFirstObjectByType<DeerSpawner>();
        BuildUI();
    }

    void Update()
    {
        boltTimer -= Time.deltaTime;
        messageTimer -= Time.deltaTime;
        message.alpha = Mathf.Clamp01(messageTimer / 0.5f);

        if (scope == null || !scope.IsScoped || scope.ScopeAlpha < 0.9f) return;
        if (boltTimer > 0f) return;
        if (Input.GetMouseButtonDown(0)) Fire();
    }

    void Fire()
    {
        boltTimer = boltTime;
        scope.Recoil(recoil);
        PlaySounds();

        Vector2 p = scope.ScopeWorldPoint;
        DeerController hit = DeerAtPoint(p, out Vector2 localPx);
        var shot = new Shot { result = Result.Miss, reason = "MISS" };

        if (hit != null)
        {
            shot.deerClass = hit.deerClass;
            shot.result = Judge(hit, localPx, out shot.reason);
            if (shot.result == Result.Kill) hit.Kill();
            else hit.Wound();
        }

        SpookOthers(hit, p);
        if (spawner != null) spawner.AddPressure();

        Shots.Add(shot);
        OnShot?.Invoke(shot);
        ShowMessage(shot);
    }

    // ---------- hit test ----------

    // Frontmost deer with a solid pixel under the point. localPx = point in sprite pixels
    // from the deer's feet, mirrored so it always reads as if the deer faces right.
    DeerController DeerAtPoint(Vector2 p, out Vector2 localPx)
    {
        DeerController best = null;
        localPx = Vector2.zero;
        int bestOrder = int.MinValue;
        foreach (var col in Physics2D.OverlapPointAll(p))
        {
            var dc = col.GetComponent<DeerController>();
            if (dc == null || dc.State == DeerController.DeerState.Dead) continue;
            if (!SolidPixel(dc, p, out Vector2 lp)) continue;
            if (dc.Renderer.sortingOrder > bestOrder)
            {
                bestOrder = dc.Renderer.sortingOrder;
                best = dc;
                localPx = lp;
            }
        }
        return best;
    }

    bool SolidPixel(DeerController dc, Vector2 p, out Vector2 localPx)
    {
        Sprite s = dc.Renderer.sprite;
        Vector3 l = dc.transform.InverseTransformPoint(p);
        float lx = l.x * s.pixelsPerUnit, ly = l.y * s.pixelsPerUnit;
        if (dc.FacingLeft) lx = -lx;
        localPx = new Vector2(lx, ly);

        Rect r = s.textureRect;
        int tx = Mathf.FloorToInt(r.x + s.pivot.x + lx);
        int ty = Mathf.FloorToInt(r.y + s.pivot.y + ly);
        if (tx < r.xMin || tx >= r.xMax || ty < r.yMin || ty >= r.yMax) return false;
        return s.texture.GetPixel(tx, ty).a > 0.5f;
    }

    // ---------- kill or wound ----------

    Result Judge(DeerController dc, Vector2 px, out string reason)
    {
        View view = dc.CurrentView;
        if (view == View.Front || view == View.Back)
        {
            reason = "BAD ANGLE";
            return Result.Wound;
        }

        // where the vitals are in this view (same 3D layout as the placeholder art)
        float size = dc.BodySize;
        float h = view switch { View.Front34 => 45f, View.Back34 => -45f, _ => 0f } * Mathf.Deg2Rad;
        float tilt = 18f * Mathf.Deg2Rad;
        float f = 7.5f, u = 20f;
        Vector2 vitals = new Vector2(f * Mathf.Cos(h), u * Mathf.Cos(tilt) - f * Mathf.Sin(h) * Mathf.Sin(tilt)) * size;

        float radius = vitalRadius * size;
        if (view == View.Front34) radius *= towardTightness;

        if (Vector2.Distance(px, vitals) <= radius)
        {
            reason = "CLEAN KILL";
            return Result.Kill;
        }
        reason = view == View.Front34 ? "TOUGH ANGLE" : "POOR HIT";
        return Result.Wound;
    }

    void SpookOthers(DeerController hit, Vector2 p)
    {
        // the shot's "spot" on the plot: the deer hit, or the deer nearest the reticle
        float spot = -1f, bestD = float.MaxValue;
        var all = FindObjectsByType<DeerController>(FindObjectsSortMode.None);
        if (hit != null) spot = hit.Distance;
        else
        {
            foreach (var d in all)
            {
                float sd = ((Vector2)d.transform.position - p).sqrMagnitude;
                if (sd < bestD) { bestD = sd; spot = d.Distance; }
            }
        }

        foreach (var d in all)
        {
            if (d == hit || d.State == DeerController.DeerState.Dead) continue;
            bool close = spot >= 0f && Mathf.Abs(d.Distance - spot) < spookRange;
            if (close || Random.value < 0.5f) d.Spook();
            else d.TriggerHeadUp();
        }
    }

    // ---------- feedback ----------

    void ShowMessage(Shot s)
    {
        string name = s.deerClass switch
        {
            DC.Fawn => "FAWN", DC.Doe => "DOE", DC.BigDoe => "BIG DOE", DC.ButtonBuck => "BUTTON BUCK",
            DC.Spike => "SPIKE", DC.OkBuck => "OK BUCK", _ => "MONSTER BUCK"
        };
        switch (s.result)
        {
            case Result.Kill:
                message.text = "CLEAN KILL: " + name;
                message.color = new Color32(0xf3, 0xd4, 0x7a, 0xff);
                break;
            case Result.Wound:
                message.text = "WOUNDED " + name + ": " + s.reason + "\nIT RAN OFF";
                message.color = new Color32(0xef, 0x6a, 0x5a, 0xff);
                break;
            default:
                message.text = "MISS";
                message.color = new Color32(0xc2, 0xbc, 0xb6, 0xff);
                break;
        }
        messageTimer = 3f;
    }

    void PlaySounds()
    {
        if (MusicManager.instance != null && MusicManager.instance.IsMuted) return;
        audioSrc.PlayOneShot(shotClip, shotVolume);
        Invoke(nameof(PlayBolt), 0.45f);
    }

    void PlayBolt()
    {
        if (MusicManager.instance != null && MusicManager.instance.IsMuted) return;
        audioSrc.PlayOneShot(boltClip, shotVolume * 0.5f);
    }

    void BuildUI()
    {
        var canvasGO = new GameObject("RifleCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var go = new GameObject("ShotMessage", typeof(RectTransform));
        go.transform.SetParent(canvasGO.transform, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(1400f, 120f);
        rt.anchoredPosition = new Vector2(0f, -330f);
        message = go.AddComponent<TextMeshProUGUI>();
        if (font != null) message.font = font;
        message.fontSize = 26f;
        message.alignment = TextAlignmentOptions.Center;
        message.alpha = 0f;
    }

    // ---------- sounds (made in code; can swap for Python-made clips later) ----------

    // crack + boom + two echoes off the treeline
    static AudioClip MakeShot()
    {
        int rate = 44100, n = (int)(rate * 1.8f);
        var data = new float[n];
        float low = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float noise = Random.Range(-1f, 1f);
            low += (noise - low) * 0.08f;                        // one-pole low-pass
            data[i] = noise * Mathf.Exp(-t / 0.012f) * 0.8f      // crack
                    + low * Mathf.Exp(-t / 0.18f) * 3.5f;        // boom
        }
        AddEcho(data, (int)(rate * 0.35f), 0.3f);
        AddEcho(data, (int)(rate * 0.8f), 0.15f);
        Normalize(data, 0.95f);
        var clip = AudioClip.Create("RifleShot", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // bolt back, bolt forward: two short metal clicks
    static AudioClip MakeBolt()
    {
        int rate = 44100, n = (int)(rate * 0.5f);
        var data = new float[n];
        int[] starts = { 0, (int)(rate * 0.28f) };
        foreach (int s in starts)
        {
            float prev = 0f;
            for (int i = 0; i < rate * 0.04f && s + i < n; i++)
            {
                float noise = Random.Range(-1f, 1f);
                float high = noise - prev;                       // crude high-pass = metallic
                prev = noise;
                data[s + i] += high * Mathf.Exp(-i / (rate * 0.008f));
            }
        }
        Normalize(data, 0.8f);
        var clip = AudioClip.Create("RifleBolt", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void AddEcho(float[] d, int delay, float gain)
    {
        float low = 0f;
        var src = (float[])d.Clone();
        for (int i = delay; i < d.Length; i++)
        {
            low += (src[i - delay] - low) * 0.15f;               // echoes come back muffled
            d[i] += low * gain;
        }
    }

    static void Normalize(float[] d, float peak)
    {
        float max = 0.0001f;
        foreach (float v in d) max = Mathf.Max(max, Mathf.Abs(v));
        for (int i = 0; i < d.Length; i++) d[i] = d[i] / max * peak;
    }
}
