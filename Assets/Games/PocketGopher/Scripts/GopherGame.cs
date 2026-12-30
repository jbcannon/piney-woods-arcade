using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pocket Gopher Dig: the game flow (phase 6).
//  - Levels: 10 of them, 2 days of 5 times of day (predawn to morning).
//    Bury or crush every snake to clear a level. Each new level is a fresh board
//    with more and faster snakes that shake off sand quicker.
//    Clear level 10 to win, with a bonus for each life left.
//  - Lives: caught or crushed = lose one. Out of lives = game over.
//  - Score: kicked snakes are worth more the deeper they were. Limestone crushes are
//    worth a lot, more for each extra snake under the same rock.
//  - Screens: "DAY 1: PREDAWN / LEVEL n/10 / soil / FIELD NOTE / SPACE TO START",
//    "LEVEL CLEAR!", then the shared GameOverCard for GAME OVER or YOU WIN.
//  - The score, lives, level and sand meter are in the shared ScoreStrip.
//  - Pickups: tuber (bonus, worth more each level) and fossils (counted for the end screen).
//    The world is frozen (Time.timeScale = 0) on every screen.
// Goes on the same object as GopherSoil. Builds its own HUD.
[RequireComponent(typeof(GopherSoil))]
public class GopherGame : MonoBehaviour
{
    public static GopherGame instance;

    [Header("Lives")]
    public int startLives = 3;

    [Header("Levels")]
    [Tooltip("Clear this many to win.")]
    public int totalLevels = 10;
    [Tooltip("Levels in one day: one per time of day, predawn to morning.")]
    public int levelsPerDay = 5;
    public string[] timesOfDay = { "PREDAWN", "FIRST LIGHT", "DAWN", "SUNRISE", "MORNING" };
    [Tooltip("One sky per time of day, same order (gopher_sky_1_predawn ... 5_morning).")]
    public Sprite[] skies;
    public int startSnakes = 3;
    [Tooltip("One more snake every this many levels (3 = 3,3,3,4,4,4,5,5,5,6).")]
    public int levelsPerExtraSnake = 3;
    public int maxSnakes = 6;
    [Tooltip("Fire ants show up from this level on. Some of the enemies above are ants instead of snakes.")]
    public int antsFromLevel = 2;
    [Tooltip("One more ant colony every this many levels after that (1 on levels 2-4, 2 on 5-7, 3 on 8-10).")]
    public int levelsPerExtraAnts = 3;
    [Tooltip("Snakes get this much faster each level (0.06 = 6%).")]
    public float speedUpPerLevel = 0.06f;
    public float maxSpeedUp = 1.6f;
    [Tooltip("Shake Off Time on level 1 (seconds a snake takes to shake off each kick of sand).")]
    public float startShakeOffTime = 0.31f;
    [Tooltip("Shake Off Time gets this much shorter each level (0.02 = 2%).")]
    public float shakeOffDropPerLevel = 0.02f;
    [Tooltip("...but never shorter than this share of the level 1 time (0.8 = 80%).")]
    public float minShakeOff = 0.8f;
    [Tooltip("The last snake starts running for the surface from this level on.")]
    public int fleeFromLevel = 4;
    [Tooltip("Seconds the LEVEL CLEAR message stays up.")]
    public float levelClearPause = 2f;

    [Header("Glow bonus round (no enemies: dig up things that glow under UV light)")]
    [Tooltip("A bonus round comes after every this many levels (2 = after levels 2, 4, 6, 8 and 10).")]
    public int bonusEvery = 2;
    [Tooltip("Seconds to find the glowing critters.")]
    public float bonusSeconds = 60f;
    [Tooltip("Glowing things on the first bonus round; this many more each bonus round after (8, 10, 12, 14, 16).")]
    public int firstBonusItems = 8;
    public int moreItemsPerBonus = 2;
    public int glowPoints = 200;
    [Tooltip("Extra points for finding every glowing thing before time runs out, on the first bonus round.")]
    public int allFoundBonus = 3000;
    [Tooltip("The find-them-all bonus grows by this much each bonus round (3000, 4000, 5000, 6000, 7000).")]
    public int moreBonusPerRound = 1000;
    [Tooltip("The bonus music speeds up when this many seconds are left.")]
    public float hurryAt = 10f;
    [Tooltip("Field note shown on the bonus round card (0 = first). 4 = Gophers That Glow.")]
    public int glowNote = 4;
    [Tooltip("TEST: tick this to start the game right on the bonus round.")]
    public bool testBonusRound;

    [Header("Points")]
    [Tooltip("A kicked snake, by soil layer from the top.")]
    public int[] kickPoints = { 200, 300, 400, 500 };
    [Tooltip("First snake under a falling rock.")]
    public int crushPoints = 1000;
    [Tooltip("Each more snake under the same rock (so 2 = 2500, 3 = 4000).")]
    public int extraCrushPoints = 1500;
    [Tooltip("Winning bonus for each life left after level 10.")]
    public int lifeBonus = 2000;
    [Tooltip("Tuber on level 1; worth this much more each level after.")]
    public int tuberPoints = 400;
    public int tuberPointsPerLevel = 200;
    public int fossilPoints = 300;
    [Tooltip("Extra line on the level 1 start screen.")]
    public string firstLevelTip = "DIG UP THE TWINKLING FOSSILS IN THE WHITE LIMESTONE!";

    [Tooltip("Controls line on the level start card (the shared FieldNoteCard).")]
    public string controls = "ARROWS OR WASD: DIG     SPACE: KICK SAND TO BURY THEM";

    [Header("HUD")]
    public TMP_FontAsset font;
    public Color textColor = new Color32(243, 212, 122, 255);
    public Color panelColor = new Color(0.05f, 0.08f, 0.06f, 0.8f);
    public Color noteColor = new Color32(168, 196, 140, 255);      // sage, like the Turtle Drift notes
    [Tooltip("Seconds a pickup message (like FOSSIL +300) stays up.")]
    public float eventTime = 2f;

    enum State { Ready, Playing, LevelClear, GameOver }
    State state;
    float stateTime;
    int lives, score, level, fossils;
    float eventTimer;
    GameObject panel;
    TextMeshProUGUI eventText;

    GopherSoil soil;
    ScoreStrip strip;                        // lives, sand meter, score and level across the top
    GopherLoadMeter meter;
    Sprite lifeSprite, lifeLostSprite;       // from this game's Resources folder
    TextMeshProUGUI messageText;
    FieldNoteCard card;                      // shared level start / pause card with the field notes
    int readyFrame;                          // frame this level's card was asked for
    ScoreToast crushLabel;                   // last CRUSH! label, replaced by DOUBLE CRUSH!

    const string ScoreName = "PocketGopher"; // name used for saved scores

    public bool Playing => state == State.Playing && !FieldNoteCard.IsOpen;

    void Awake()
    {
        instance = this;
        soil = GetComponent<GopherSoil>();
        card = GetComponent<FieldNoteCard>();
        // Pocket Gopher's own card colors (the game over card uses them too): dark soil, red clay border
        card.cardColor = new Color32(36, 24, 18, 245);
        card.borderColor = new Color32(196, 112, 60, 255);
    }

    void Start()
    {
        BuildHud();
        NewGame();
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;                 // never leave the game frozen when the scene changes
        AudioListener.pause = false;
    }

    // ---------- flow ----------

    void NewGame()
    {
        lives = startLives;
        score = 0;
        level = 1;
        fossils = 0;
        if (testBonusRound && bonusEvery > 0)
        {
            level = bonusEvery;
            StartBonus();
            return;
        }
        StartLevel();
    }

    void StartLevel()
    {
        inBonus = false;
        soil.bonusRound = false;
        GopherAudio.SetBonus(false);
        int snakes = Mathf.Min(maxSnakes, startSnakes + (level - 1) / levelsPerExtraSnake);
        float speed = Mathf.Min(maxSpeedUp, 1f + speedUpPerLevel * (level - 1));
        float shake = startShakeOffTime * Mathf.Max(minShakeOff, 1f - shakeOffDropPerLevel * (level - 1));
        int timeIndex = (level - 1) % levelsPerDay;

        soil.lastSnakeFlees = level >= fleeFromLevel;
        soil.sky = skies != null && skies.Length > 0 ? skies[timeIndex % skies.Length] : null;
        soil.timeOfDay = timeIndex;
        GopherAudio.SetTimeOfDay(timeIndex);   // the tune gets louder as the day gets lighter
        GopherAudio.SetFleeing(false);
        soil.soilIndex = (level - 1) % soil.soilTypes.Length;      // sandhill, clayey upland, shallow limestone, ...
        int ants = level < antsFromLevel ? 0 : Mathf.Min(snakes - 1, 1 + (level - antsFromLevel) / levelsPerExtraAnts);
        soil.BuildLevel(snakes, ants, speed, shake);

        SetState(State.Ready);
        ShowMessage("");
        card.gameTitle = "LEVEL " + level + "/" + totalLevels;   // the sky shows the time of day; no need to say it
        card.controls = controls + "\n" + (level == 1 ? firstLevelTip : "SOIL: " + soil.SoilName);
        readyFrame = Time.frameCount;
        card.ShowReady((level - 1) / 2);         // a new field note every 2 levels; Space starts
        UpdateHud();
    }

    // ---------- glow bonus round ----------
    // Night, under a researcher's UV light: no enemies or rocks, just glowing things to dig up
    // before the clock runs out. Comes after every bonusEvery levels.
    bool inBonus;
    float bonusTimer;
    int glowFound;
    int bonusPrize;                          // points for finding them all this round

    void StartBonus()
    {
        inBonus = true;
        glowFound = 0;
        bonusTimer = bonusSeconds;
        soil.bonusRound = true;
        int round = Mathf.Max(0, level / Mathf.Max(1, bonusEvery) - 1);   // 0 = first bonus round
        soil.glowItemCount = firstBonusItems + moreItemsPerBonus * round;
        bonusPrize = allFoundBonus + moreBonusPerRound * round;
        soil.lastSnakeFlees = false;
        soil.sky = skies != null && skies.Length > 0 ? skies[0] : null;    // dark, predawn sky
        soil.timeOfDay = 0;
        soil.soilIndex = (level - 1) % soil.soilTypes.Length;
        GopherAudio.SetTimeOfDay(0);
        GopherAudio.SetFleeing(false);
        GopherAudio.SetBonus(true);
        soil.BuildLevel(0, 0, 1f, 1f);

        SetState(State.Ready);
        ShowMessage("");
        card.gameTitle = "GLOW BONUS ROUND";
        card.controls = "NO ENEMIES! DIG UP THE GLOWING CRITTERS\nFIND ALL " + soil.glowItemCount + " IN " + Mathf.RoundToInt(bonusSeconds) + " SECONDS FOR +" + bonusPrize;
        readyFrame = Time.frameCount;
        card.ShowReady(glowNote);
        UpdateHud();
    }

    void EndBonus()
    {
        if (state != State.Playing) return;
        bool all = glowFound >= soil.glowItemCount;
        if (all) AddScore(bonusPrize);
        SetState(State.LevelClear);
        GopherAudio.SetHurry(false);
        ShowMessage((all ? "FOUND THEM ALL!" : "TIME!") +
                    "\n\nGLOWING CRITTERS FOUND " + glowFound + "/" + soil.glowItemCount);
        GopherAudio.PlayJingle(GopherAudio.Jingle.LevelClear);
    }

    void SetState(State s)
    {
        state = s;
        stateTime = Time.unscaledTime;
        Time.timeScale = s == State.Playing ? 1f : 0f;
    }

    void Update()
    {
        // the card handles Esc / P (pause), the field notes and Q while it is open
        card.pauseAllowed = state == State.Playing;
        if (FieldNoteCard.IsOpen) return;

        float waited = Time.unscaledTime - stateTime;   // the world is frozen on screens, so use real time

        if (eventTimer > 0f)
        {
            eventTimer -= Time.unscaledDeltaTime;
            if (eventTimer <= 0f) eventText.text = "";
        }

        switch (state)
        {
            case State.Ready:
                // go once this level's card has been closed with Space (on level 1 it may not be open yet)
                if (FieldNoteCard.ClosedFrame >= readyFrame) SetState(State.Playing);
                break;

            case State.Playing:
                if (inBonus)
                {
                    bonusTimer -= Time.deltaTime;
                    UpdateRight();
                    if (bonusTimer <= hurryAt) GopherAudio.SetHurry(true);
                    if (bonusTimer <= 0f) EndBonus();
                }
                break;

            case State.LevelClear:
                if (waited >= levelClearPause * (inBonus ? 1.5f : 1f))
                {
                    if (!inBonus && bonusEvery > 0 && level % bonusEvery == 0) StartBonus();
                    else if (level >= totalLevels) Win();
                    else { level++; StartLevel(); }
                }
                break;

            case State.GameOver:
                break;                                   // the game over card takes it from here
        }
    }

    // ---------- called by the board ----------

    // Caught or crushed. True = lives left (respawn), false = game over.
    public bool LoseLife()
    {
        lives--;
        UpdateHud();
        if (lives > 0) { GopherAudio.PlayJingle(GopherAudio.Jingle.Caught); return true; }
        GopherAudio.PlayJingle(GopherAudio.Jingle.GameOver);
        return false;                      // the player calls GameOver after the death moment
    }

    public void LevelCleared()
    {
        if (state != State.Playing) return;
        SetState(State.LevelClear);
        GopherAudio.SetFleeing(false);
        ShowMessage("LEVEL CLEAR!");
        GopherAudio.PlayJingle(GopherAudio.Jingle.LevelClear);
    }

    // layer: 0 = top soil layer, deeper = more points
    public void SnakeKicked(int layer, Vector3 worldPos)
    {
        int points = kickPoints[Mathf.Clamp(layer, 0, kickPoints.Length - 1)];
        ScoreToast.Points(points, worldPos);
        AddScore(points);
    }

    // nth: 1 for the first snake under this rock, 2 for the second...
    public void SnakeCrushed(int nth, Vector3 worldPos)
    {
        int points = nth == 1 ? crushPoints : extraCrushPoints;
        ScoreToast.Points(points, worldPos, nth - 1);
        if (nth > 1 && crushLabel != null) crushLabel.Remove();
        crushLabel = ScoreToast.Special(nth == 1 ? "CRUSH!" : nth == 2 ? "DOUBLE CRUSH!" : "TRIPLE CRUSH!", worldPos, nth);
        AddScore(points);
    }

    // The gopher picked up a tuber or a fossil.
    public void PickedUp(GopherPickup p)
    {
        int points;
        if (p.IsGlow)
        {
            glowFound++;
            points = glowPoints;
            GopherAudio.Play(GopherAudio.Sfx.Fossil);
            ScoreToast.Points(points, p.transform.position);
            ScoreToast.Label(p.Name, p.transform.position, 1);    // what it was, over the points
            AddScore(points);
            if (glowFound >= soil.glowItemCount)
            {
                ScoreToast.Points(bonusPrize, p.transform.position, 2);
                ScoreToast.Special("ALL FOUND!", p.transform.position, 3);                  // gold over the points, like CRUSH!
                EndBonus();
            }
            return;
        }
        if (p.IsFossil)
        {
            fossils++;
            points = fossilPoints;
            GopherAudio.Play(GopherAudio.Sfx.Fossil);
            ScoreToast.Special(p.Name + "!", p.transform.position, 1);   // rare find: gold
        }
        else
        {
            points = tuberPoints + tuberPointsPerLevel * (level - 1);
            GopherAudio.Play(GopherAudio.Sfx.Tuber);
            ScoreToast.Label(p.Name, p.transform.position, 1);
        }
        ScoreToast.Points(points, p.transform.position);
        AddScore(points);
    }

    string FossilLine() => "FOSSILS FOUND " + fossils + "/" + totalLevels * soil.fossilsPerLevel;

    void ShowEvent(string text)
    {
        eventText.text = text;
        eventTimer = eventTime;
    }

    // Big message in the middle of the screen, on a dark panel. Empty = hide both.
    void ShowMessage(string text)
    {
        messageText.text = text;
        panel.SetActive(text.Length > 0);
    }

    void AddScore(int points)
    {
        score += points;
        UpdateHud();
    }

    public void GameOver()
    {
        SetState(State.GameOver);
        UpdateHud();
        StartCoroutine(ShowCard("GAME OVER", null));
    }

    // All 10 levels cleared: the lives bonus counts up on the card.
    void Win()
    {
        int bonus = lives * lifeBonus;
        score += bonus;
        SetState(State.GameOver);
        ShowMessage("");
        var bonuses = new List<GameOverCard.Bonus>();
        if (bonus > 0) bonuses.Add(new GameOverCard.Bonus("LIVES LEFT " + lives, bonus));
        StartCoroutine(ShowCard("YOU WIN!", bonuses));
    }

    // The card saves the score. Space plays again, Q goes to the menu.
    IEnumerator ShowCard(string title, List<GameOverCard.Bonus> bonuses)
    {
        yield return new WaitForSecondsRealtime(0.8f);   // see what happened first (the world is frozen)
        GameOverCard.Show(ScoreName, title, score, FossilLine(), bonuses);
    }

    // ---------- HUD ----------

    // Overlay canvas like the other games: 1920 x 1080 reference, so 6 canvas units = 1 art pixel.
    // The shared ScoreStrip goes across the top; this canvas holds the messages and pop-ups.
    void BuildHud()
    {
        GameObject cv = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
        cv.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = cv.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;

        strip = ScoreStrip.Create(ScoreName, font);
        lifeSprite = Resources.Load<Sprite>("gopher_life_icon");
        lifeLostSprite = Resources.Load<Sprite>("gopher_life_icon_empty");
        eventText = MakeText(cv.transform, new Vector2(0.5f, 1), new Vector2(0, -138), 36, TextAlignmentOptions.Top);
        eventText.color = noteColor;

        // dark panel behind the big messages so they read over any sky or soil
        panel = new GameObject("MessagePanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(cv.transform, false);
        RectTransform prt = (RectTransform)panel.transform;
        prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f);
        prt.anchoredPosition = new Vector2(0, -20);
        prt.sizeDelta = new Vector2(1560, 900);
        Image pimg = panel.GetComponent<Image>();
        pimg.color = panelColor;
        pimg.raycastTarget = false;

        messageText = MakeText(cv.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -20), 48, TextAlignmentOptions.Center);
        messageText.rectTransform.sizeDelta = new Vector2(1440, 840);
        messageText.lineSpacing = 12;
        messageText.richText = true;
    }

    // Called by the gopher: tiles of sand it is carrying.
    public void ShowLoad(int load, int maxLoad)
    {
        if (strip == null) return;
        if (meter == null) meter = GopherLoadMeter.Create(strip.Bar, maxLoad, 48f + startLives * 138f + 18f);   // right of the lives
        meter.Show(load);
    }

    TextMeshProUGUI MakeText(Transform parent, Vector2 anchor, Vector2 pos, float size, TextAlignmentOptions align)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(1600, 600);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.color = textColor;
        t.raycastTarget = false;
        return t;
    }

    void UpdateHud()
    {
        strip.SetScore(score);
        strip.SetLives(lives, startLives, lifeSprite, lifeLostSprite);
        UpdateRight();
    }

    // Right end of the strip: the level, or the clock in a bonus round.
    void UpdateRight()
    {
        if (!inBonus) { strip.SetRight("LEVEL " + level + "/" + totalLevels); return; }
        strip.SetRight("TIME " + Mathf.CeilToInt(Mathf.Max(0f, bonusTimer)), bonusTimer <= hurryAt ? new Color(1f, 0.35f, 0.3f) : ScoreStrip.Gold);
    }
}
