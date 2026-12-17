using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DC = DeerController.DeerClass;

// Spawns groups of deer onto the food plot and owns the plot geometry.
// Ground is in meters (x across, distance from the stand); Project() turns it
// into screen position and size so it lines up with the plot background
// (plot_*.png at position 0,0 scale 1, camera at 0,0 with Size 5).
public class DeerSpawner : MonoBehaviour
{
    [Header("Plot (meters)")]
    public float plotHalfWidth = 6f;       // plot is 12 m wide
    public float plotLength = 80f;         // far treeline is 80 m from the stand
    public float closestDistance = 22f;    // deer don't come closer than this
    public float deerSize = 1f;            // tweak if deer look too big or small

    [Header("Groups (seconds between groups)")]
    public float intervalDawn = 18f;
    public float intervalMidday = 40f;
    public float intervalDusk = 12f;
    public int maxDeer = 12;
    public float emergeDelayMin = 1.5f;    // gap between deer stepping out
    public float emergeDelayMax = 4f;

    [Header("Pressure (shots make the plot go quiet)")]
    public float pressurePerShot = 1f;
    public float pressureDecay = 1f / 45f;   // per second: one shot wears off in about 45 s
    public float monsterMaxPressure = 0.4f;  // the big one only shows when it's quiet
    public float monsterChanceDusk = 0.18f;
    public float monsterChanceOther = 0.05f;

    public float Pressure { get; private set; }
    public void AddPressure() => Pressure += pressurePerShot;

    // From the background art: vanishing point 40 px above center, plot edges
    // spread 170 px per 130 px down, far end of plot 24 px below the horizon.
    const float HorizonY = 40f / 18f;
    const float EdgeSlope = 170f / 130f;
    const float FarEndDrop = 24f / 18f;
    const float SpriteUnitsPerMeter = 28f / 18f;   // deer sheets: ~28 px per meter

    float camHeight, focal, timer = 3f;
    readonly List<DeerController> deer = new List<DeerController>();

    void Awake()
    {
        camHeight = plotHalfWidth / EdgeSlope;
        focal = plotLength * FarEndDrop / camHeight;
    }

    void Update()
    {
        if (DayNightManager.Instance == null) return;
        var phase = DayNightManager.Instance.CurrentPhase;
        if (phase == DayNightManager.TimePhase.PreNight || phase == DayNightManager.TimePhase.Night) return;

        Pressure = Mathf.Max(0f, Pressure - pressureDecay * Time.deltaTime);
        // pressure slows the clock toward the next group
        timer -= Time.deltaTime / (1f + Pressure);
        if (timer > 0f) return;

        float interval = phase == DayNightManager.TimePhase.Dawn ? intervalDawn
                       : phase == DayNightManager.TimePhase.Dusk ? intervalDusk
                       : intervalMidday;
        timer = interval * Random.Range(0.7f, 1.3f);

        deer.RemoveAll(d => d == null);
        if (deer.Count < maxDeer) StartCoroutine(SpawnGroup(RollGroup()));
    }

    // ---------- groups ----------

    List<DC> RollGroup()
    {
        var g = new List<DC>();
        float r = Random.value;
        if (r < 0.5f)
        {
            // doe group: 1-3 adults, 0-2 young (fawns and button bucks)
            g.Add(Random.value < 0.4f ? DC.BigDoe : DC.Doe);
            int adults = Random.Range(0, 3);
            for (int i = 0; i < adults; i++) g.Add(Random.value < 0.3f ? DC.BigDoe : DC.Doe);
            int young = Random.Range(0, 3);
            for (int i = 0; i < young; i++) g.Add(Random.value < 0.6f ? DC.Fawn : DC.ButtonBuck);
        }
        else if (r < 0.75f)
        {
            g.Add(RollBuck());                     // lone buck
        }
        else if (r < 0.85f)
        {
            g.Add(RollBuck()); g.Add(RollBuck());  // bachelor pair
        }
        else
        {
            // buck trailing does
            g.Add(Random.value < 0.5f ? DC.BigDoe : DC.Doe);
            if (Random.value < 0.5f) g.Add(DC.Doe);
            g.Add(RollBuck());
        }
        if (g.Count > 5) g.RemoveRange(5, g.Count - 5);
        return g;
    }

    DC RollBuck()
    {
        bool dusk = DayNightManager.Instance.CurrentPhase == DayNightManager.TimePhase.Dusk;
        float monster = Pressure > monsterMaxPressure ? 0f : dusk ? monsterChanceDusk : monsterChanceOther;
        if (Random.value < monster) return DC.MonsterBuck;
        return Random.value < 0.45f ? DC.Spike : DC.OkBuck;
    }

    IEnumerator SpawnGroup(List<DC> group)
    {
        Vector2 entry = RandomEntry();
        Vector2 firstTarget = RandomPointNear(entry, 15f);
        DeerController leader = null;

        foreach (DC cls in group)
        {
            var go = new GameObject("Deer_" + cls);
            var d = go.AddComponent<DeerController>();
            Vector2 start = entry + new Vector2(Random.Range(-1f, 1f), Random.Range(-1.5f, 1.5f));
            Vector2 tgt = leader == null ? firstTarget
                        : ClampToPlot(firstTarget + new Vector2(Random.Range(-3f, 3f), Random.Range(-4f, 4f)));
            d.leader = leader;
            d.Init(this, cls, start.x, start.y, tgt);
            if (leader == null) leader = d;
            deer.Add(d);

            yield return new WaitForSeconds(Random.Range(emergeDelayMin, emergeDelayMax));
        }
    }

    // ---------- plot geometry ----------

    // Ground (meters) -> world position and sprite scale.
    public void Project(float x, float dist, out Vector3 pos, out float scale)
    {
        dist = Mathf.Max(dist, 1f);
        pos = new Vector3(x * focal / dist, HorizonY - camHeight * focal / dist, 0f);
        scale = deerSize * focal / (dist * SpriteUnitsPerMeter);
    }

    public int SortingOrder(float dist) => 1000 - Mathf.RoundToInt(dist * 10f);

    Vector2 RandomEntry()
    {
        // far treeline 40%, left or right edge 30% each
        float r = Random.value;
        if (r < 0.4f)
            return new Vector2(Random.Range(-plotHalfWidth * 0.8f, plotHalfWidth * 0.8f), plotLength + 1f);
        float side = r < 0.7f ? -1f : 1f;
        return new Vector2(side * (plotHalfWidth + 2f), Random.Range(closestDistance + 10f, plotLength - 5f));
    }

    public Vector2 ClampToPlot(Vector2 p)
    {
        return new Vector2(
            Mathf.Clamp(p.x, -plotHalfWidth + 1f, plotHalfWidth - 1f),
            Mathf.Clamp(p.y, closestDistance, plotLength - 2f));
    }

    public Vector2 RandomPointNear(Vector2 from, float range)
    {
        return ClampToPlot(from + new Vector2(Random.Range(-range, range) * 0.5f, Random.Range(-range, range)));
    }

    // Closest way out: left edge, right edge, or far treeline.
    public Vector2 NearestExit(Vector2 p)
    {
        float toLeft = p.x + plotHalfWidth;
        float toRight = plotHalfWidth - p.x;
        float toFar = (plotLength - p.y) * 0.5f;   // walking away looks natural, so favor it a bit
        if (toFar < toLeft && toFar < toRight) return new Vector2(p.x, plotLength + 3f);
        return new Vector2((toLeft < toRight ? -1f : 1f) * (plotHalfWidth + 3f), p.y);
    }

    // A point well past an exit so the deer keeps walking into the woods.
    public Vector2 ExitBeyond(Vector2 exit)
    {
        if (exit.y > plotLength) return new Vector2(exit.x, plotLength + 10f);
        return new Vector2(Mathf.Sign(exit.x) * (plotHalfWidth + 10f), exit.y);
    }

    public bool IsOffPlot(float x, float dist) => Mathf.Abs(x) > plotHalfWidth + 0.5f || dist > plotLength;
    public bool IsGone(float x, float dist) => Mathf.Abs(x) > plotHalfWidth + 6f || dist > plotLength + 6f;
}
