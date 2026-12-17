using UnityEngine;

// One deer on the food plot. It lives on the ground in meters:
//   groundX  = across the plot (0 = middle, + = right)
//   distance = meters from the stand (bigger = farther away)
// DeerSpawner.Project() turns that into a screen position and size.
// heading: 0 = walking screen-right, 90 = toward the stand, -90 = away, 180 = left.
// The spawner creates deer in code and calls Init(); no prefab needed.
public class DeerController : MonoBehaviour
{
    public enum DeerClass { Fawn, Doe, BigDoe, ButtonBuck, Spike, OkBuck, MonsterBuck }
    public enum DeerState { Entering, Walking, Feeding, Looking, Alert, Leaving, Spooked, Dead }

    [Header("Identity (set by spawner)")]
    public DeerClass deerClass;
    public DeerController leader;          // group members follow this deer

    [Header("Movement (meters, seconds)")]
    public float walkSpeed = 1f;           // randomized per deer in Init
    public float spookSpeed = 9f;
    public float turnRate = 70f;           // degrees per second
    public float strideLength = 0.9f;      // meters per full 4-frame walk cycle

    [Header("Timing")]
    public float feedTimeMin = 1f;         // head down between steps
    public float feedTimeMax = 3f;
    public float lookTimeMin = 0.6f;       // head-up glances
    public float lookTimeMax = 2f;
    public float grazeStepChance = 0.5f;   // after feeding: take a few steps...
    public float lookChance = 0.3f;        // ...or look up; otherwise walk to a new spot
    public float grazeSpeedFactor = 0.5f;  // grazing steps are slow
    public float alertTime = 3f;
    public float stayTimeMin = 40f;        // time on the plot before wandering off
    public float stayTimeMax = 90f;

    public DeerState State { get; private set; }
    public float GroundX => groundX;
    public float Distance => distance;
    public float Heading => heading;
    public DeerSheets.View CurrentView { get; private set; }
    public bool FacingLeft => sr != null && sr.flipX;
    public SpriteRenderer Renderer => sr;
    public bool Wounded { get; private set; }
    public float BodySize => SizeOf(deerClass);

    // body size of each class, same numbers as the placeholder art script
    public static float SizeOf(DeerClass c) => c switch
    {
        DeerClass.Fawn => 0.62f,
        DeerClass.Doe => 0.86f,
        DeerClass.BigDoe => 1.0f,
        DeerClass.ButtonBuck => 0.68f,
        DeerClass.Spike => 0.86f,
        DeerClass.OkBuck => 0.96f,
        _ => 1.1f,
    };

    float groundX, distance, heading;
    Vector2 target;
    float stateTimer, stayTimer, walkCycle, fade;
    SpriteRenderer sr;
    BoxCollider2D box;
    DeerSpawner plot;
    string sheetName;
    Vector2 followOffset;
    bool grazeStep;                        // true while taking a few grazing steps

    public void Init(DeerSpawner owner, DeerClass cls, float x, float dist, Vector2 firstTarget)
    {
        plot = owner;
        deerClass = cls;
        sheetName = cls.ToString().ToLower();
        groundX = x;
        distance = dist;
        target = firstTarget;
        heading = HeadingTo(target);

        walkSpeed = Random.Range(0.6f, 1.3f) * (cls == DeerClass.Fawn ? 1.2f : 1f);
        stayTimer = Random.Range(stayTimeMin, stayTimeMax);
        followOffset = new Vector2(Random.Range(-3f, 3f), Random.Range(-4f, 4f));

        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Deer";      // draws above the Background layer
        box = gameObject.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        fade = 0f;
        State = DeerState.Entering;
        UpdateVisual(DeerSheets.Pose.Walk0);
    }

    void Update()
    {
        if (plot == null || State == DeerState.Dead) return;
        float dt = Time.deltaTime;
        stateTimer -= dt;
        stayTimer -= dt;

        // fade in when stepping out of the woods, fade out when walking back in
        bool leaving = State == DeerState.Leaving || State == DeerState.Spooked;
        float fadeSpeed = State == DeerState.Spooked ? 4f : 1f;
        fade = Mathf.MoveTowards(fade, leaving && plot.IsOffPlot(groundX, distance) ? 0f : 1f, fadeSpeed * dt);

        // the group runs when its leader runs
        if (leader != null && leader.State == DeerState.Spooked) Spook();

        DeerSheets.Pose pose = DeerSheets.Pose.Stand;

        switch (State)
        {
            case DeerState.Entering:
            case DeerState.Walking:
            case DeerState.Leaving:
                if (WalkToTarget(grazeStep ? walkSpeed * grazeSpeedFactor : walkSpeed, dt)) OnArrived();
                pose = WalkPose();
                if (State == DeerState.Walking && TimeToLeave()) StartLeaving();
                break;

            case DeerState.Feeding:
                pose = DeerSheets.Pose.Feed;
                if (stateTimer <= 0f)
                {
                    // grazing loop: a few steps, a glance up, or move on
                    float r = Random.value;
                    if (r < grazeStepChance) TakeGrazeStep();
                    else if (r < grazeStepChance + lookChance) EnterLooking();
                    else PickNewTarget();
                }
                break;

            case DeerState.Looking:
                pose = DeerSheets.Pose.Stand;
                if (stateTimer <= 0f)
                {
                    if (TimeToLeave()) StartLeaving();
                    else if (Random.value < 0.75f) EnterFeeding();
                    else PickNewTarget();
                }
                break;

            case DeerState.Alert:
                pose = DeerSheets.Pose.Alert;
                if (stateTimer <= 0f) EnterLooking();
                break;

            case DeerState.Spooked:
                WalkToTarget(spookSpeed, dt);
                walkCycle += spookSpeed * dt / strideLength;   // legs move faster
                pose = WalkPose();
                break;
        }

        if (State == DeerState.Leaving || State == DeerState.Spooked)
        {
            if (plot.IsGone(groundX, distance)) { Destroy(gameObject); return; }
        }

        UpdateVisual(pose);
    }

    // ---------- movement ----------

    // Turn toward the target and walk. Returns true when arrived.
    bool WalkToTarget(float speed, float dt)
    {
        Vector2 to = target - new Vector2(groundX, distance);
        if (to.magnitude < 0.3f) return true;

        float want = HeadingTo(target);
        heading = Mathf.MoveTowardsAngle(heading, want, turnRate * dt);

        // slow down while turning hard, so deer swing around instead of sliding
        float turnSlow = Mathf.Lerp(1f, 0.3f, Mathf.Abs(Mathf.DeltaAngle(heading, want)) / 120f);
        float step = speed * turnSlow * dt;
        float rad = heading * Mathf.Deg2Rad;
        groundX += Mathf.Cos(rad) * step;
        distance -= Mathf.Sin(rad) * step;      // heading 90 = toward the stand
        walkCycle += step / strideLength;
        return false;
    }

    float HeadingTo(Vector2 t)
    {
        Vector2 to = t - new Vector2(groundX, distance);
        return Mathf.Atan2(-to.y, to.x) * Mathf.Rad2Deg;
    }

    void OnArrived()
    {
        if (State == DeerState.Leaving) { target = plot.ExitBeyond(target); return; }
        grazeStep = false;
        EnterFeeding();
    }

    bool TimeToLeave()
    {
        if (leader != null && leader.State != DeerState.Dead) return leader.State == DeerState.Leaving;
        return stayTimer <= 0f;
    }

    void PickNewTarget()
    {
        State = DeerState.Walking;
        grazeStep = false;
        if (leader != null && leader.State != DeerState.Spooked)
            target = plot.ClampToPlot(new Vector2(leader.GroundX, leader.Distance) + followOffset);
        else
            target = plot.RandomPointNear(new Vector2(groundX, distance), 20f);
    }

    // A few slow steps, drifting a little left or right of where it faces.
    void TakeGrazeStep()
    {
        State = DeerState.Walking;
        grazeStep = true;
        float rad = (heading + Random.Range(-50f, 50f)) * Mathf.Deg2Rad;
        float len = Random.Range(0.6f, 2f);
        Vector2 p = new Vector2(groundX + Mathf.Cos(rad) * len, distance - Mathf.Sin(rad) * len);
        // followers drift back toward the leader instead of wandering off
        if (leader != null)
            p = Vector2.Lerp(p, new Vector2(leader.GroundX, leader.Distance) + followOffset, 0.3f);
        target = plot.ClampToPlot(p);
    }

    void EnterFeeding()
    {
        State = DeerState.Feeding;
        stateTimer = Random.Range(feedTimeMin, feedTimeMax);
    }

    void EnterLooking()
    {
        State = DeerState.Looking;
        stateTimer = Random.Range(lookTimeMin, lookTimeMax);
    }

    void StartLeaving()
    {
        State = DeerState.Leaving;
        grazeStep = false;
        target = plot.NearestExit(new Vector2(groundX, distance));
    }

    // ---------- called by other scripts ----------

    // Scope moved too fast: head up and stare for a few seconds.
    public void TriggerHeadUp()
    {
        if (State == DeerState.Spooked || State == DeerState.Leaving || State == DeerState.Dead) return;
        State = DeerState.Alert;
        grazeStep = false;
        stateTimer = alertTime;
    }

    // Shot or big scare: run for the nearest woods.
    public void Spook()
    {
        if (State == DeerState.Spooked || State == DeerState.Dead) return;
        State = DeerState.Spooked;
        target = plot.ExitBeyond(plot.NearestExit(new Vector2(groundX, distance)));
    }

    // Clean kill: drops where it stands. (Placeholder: the sprite tips over.)
    public void Kill()
    {
        if (State == DeerState.Dead) return;
        State = DeerState.Dead;
        box.enabled = false;
        sr.sprite = DeerSheets.Get(sheetName, CurrentView, DeerSheets.Pose.Stand);
        sr.color = new Color(0.8f, 0.8f, 0.8f, 1f);
        transform.rotation = Quaternion.Euler(0f, 0f, FacingLeft ? -80f : 80f);
    }

    // Bad shot: runs off and is lost.
    public void Wound()
    {
        Wounded = true;
        Spook();
    }

    // ---------- visuals ----------

    DeerSheets.Pose WalkPose()
    {
        int frame = Mathf.FloorToInt(walkCycle * 4f) % 4;
        return (DeerSheets.Pose)frame;
    }

    void UpdateVisual(DeerSheets.Pose pose)
    {
        // sheets face right; deer heading left are mirrored
        float h = Mathf.DeltaAngle(0f, heading);
        bool faceLeft = Mathf.Abs(h) > 90f;
        if (faceLeft) h = Mathf.DeltaAngle(0f, 180f - h);   // now in -90..90

        DeerSheets.View view;
        if (h > 67.5f) view = DeerSheets.View.Front;
        else if (h > 22.5f) view = DeerSheets.View.Front34;
        else if (h > -22.5f) view = DeerSheets.View.Side;
        else if (h > -67.5f) view = DeerSheets.View.Back34;
        else view = DeerSheets.View.Back;

        CurrentView = view;
        sr.sprite = DeerSheets.Get(sheetName, view, pose);
        sr.flipX = faceLeft;
        sr.color = new Color(1f, 1f, 1f, fade);
        sr.sortingOrder = plot.SortingOrder(distance);

        plot.Project(groundX, distance, out Vector3 pos, out float scale);
        transform.position = pos;
        transform.localScale = new Vector3(scale, scale, 1f);

        // box around the whole sprite (in sprite units, before scale); the rifle tests real pixels
        box.size = new Vector2(3.4f, 3.3f);
        box.offset = new Vector2(0f, 1.7f);
    }
}
