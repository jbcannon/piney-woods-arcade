using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pocket Gopher Dig: the game flow (phase 6).
//  - Levels: 10 of them, 2 days of 5 times of day (predawn to morning).
//    Bury or crush every snake to clear a level. Each new level is a fresh board
//    with more and faster snakes that shake off sand quicker.
//    Clear level 10 to win, with a bonus for each life left.
//  - Lives: caught or crushed = lose one. Out of lives = game over.
//  - Score: kicked snakes are worth more the deeper they were. Limestone crushes are
//    worth a lot, more for each extra snake under the same rock.
//  - Screens: "DAY 1: PREDAWN / LEVEL n OF 10 / soil / FIELD NOTE / SPACE TO START",
//    "LEVEL CLEAR!", game over or YOU WIN with the score and fossils found.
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
    [Tooltip("Seconds to find the glowing things.")]
    public float bonusTime = 45f;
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
    public Color lifeColor = new Color32(140, 96, 60, 255);
    [Tooltip("Gopher face for the lives in the HUD. Empty = brown blocks.")]
    public Sprite lifeSprite;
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
    TextMeshProUGUI scoreText, bestText, messageText;
    FieldNoteCard card;                      // shared level start / pause card with the field notes
    int readyFrame;                          // frame this level's card was asked for
    readonly List<GameObject> lifeIcons = new List<GameObject>();

    const string HighScoreKey = "HighScore_PocketGopher";

    public bool Playing => state == State.Playing && !FieldNoteCard.IsOpen;

    void Awake()
    {
        instance = this;
        soil = GetComponent<GopherSoil>();
        card = GetComponent<FieldNoteCard>();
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
        card.gameTitle = "LEVEL " + level + " OF " + totalLevels;   // the sky shows the time of day; no need to say it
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
        bonusTimer = bonusTime;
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
        card.controls = "NO ENEMIES! DIG UP THE GLOWING CRITTERS\nFIND ALL " + soil.glowItemCount + " IN " + Mathf.RoundToInt(bonusTime) + " SECONDS FOR +" + bonusPrize;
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
        ShowMessage((all ? "FOUND THEM ALL!  +" + bonusPrize : "TIME!") +
                    "\n\nGLOWING CRITTERS FOUND " + glowFound + " OF " + soil.glowItemCount);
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
                    UpdateHud();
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
                if (waited < 0.8f) break;                // short pause so mashing Space doesn't skip it
                if (Input.GetKeyDown(KeyCode.Space)) NewGame();
                else if (Input.GetKeyDown(KeyCode.Q)) SceneManager.LoadScene("MainMenu");
                break;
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
        GameOver();
        return false;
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
    public void SnakeKicked(int layer)
    {
        AddScore(kickPoints[Mathf.Clamp(layer, 0, kickPoints.Length - 1)]);
    }

    // nth: 1 for the first snake under this rock, 2 for the second...
    public void SnakeCrushed(int nth)
    {
        AddScore(nth == 1 ? crushPoints : extraCrushPoints);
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
            ShowEvent(p.Name + " +" + points);
            AddScore(points);
            if (glowFound >= soil.glowItemCount) EndBonus();
            return;
        }
        if (p.IsFossil)
        {
            fossils++;
            points = fossilPoints;
            GopherAudio.Play(GopherAudio.Sfx.Fossil);
            ShowEvent("FOSSIL " + p.Name + " +" + points);
        }
        else
        {
            points = tuberPoints + tuberPointsPerLevel * (level - 1);
            GopherAudio.Play(GopherAudio.Sfx.Tuber);
            ShowEvent(p.Name + " +" + points);
        }
        AddScore(points);
    }

    string FossilLine() => "FOSSILS FOUND " + fossils + " OF " + totalLevels * soil.fossilsPerLevel;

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

    void GameOver()
    {
        bool newBest = SaveBest();
        SetState(State.GameOver);
        UpdateHud();
        ShowMessage((newBest ? "NEW BEST!" : "GAME OVER") +
            "\n\nSCORE " + score + "\n" + FossilLine() + "\n\nSPACE PLAY AGAIN   Q MAIN MENU");
    }

    // All 10 levels cleared. Uses the game over screen's keys (Space / Q).
    void Win()
    {
        int bonus = lives * lifeBonus;
        score += bonus;
        bool newBest = SaveBest();
        SetState(State.GameOver);
        UpdateHud();
        ShowMessage("YOU WIN!" + (newBest ? "  NEW BEST!" : "") +
            "\n\nLIVES BONUS " + bonus + "\nSCORE " + score + "\n" + FossilLine() + "\n\nSPACE PLAY AGAIN   Q MAIN MENU");
    }

    // True if this score is a new high score (and saves it).
    bool SaveBest()
    {
        if (score <= PlayerPrefs.GetInt(HighScoreKey, 0)) return false;
        PlayerPrefs.SetInt(HighScoreKey, score);
        PlayerPrefs.Save();
        return true;
    }

    // ---------- HUD ----------

    // Overlay canvas like the other games: 1920 x 1080 reference, so 6 canvas units = 1 art pixel.
    // Top strip: load meter (drawn by the gopher) and lives on the left, score in the middle,
    // level and best on the right.
    void BuildHud()
    {
        GameObject cv = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
        cv.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = cv.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;

        scoreText = MakeText(cv.transform, new Vector2(0.5f, 1), new Vector2(0, -42), 36, TextAlignmentOptions.Top);
        bestText = MakeText(cv.transform, new Vector2(1, 1), new Vector2(-48, -42), 36, TextAlignmentOptions.TopRight);
        eventText = MakeText(cv.transform, new Vector2(0.5f, 1), new Vector2(0, -132), 36, TextAlignmentOptions.Top);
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


        // lives: placeholder brown blocks just right of the load meter
        for (int i = 0; i < startLives; i++)
        {
            GameObject icon = new GameObject("Life", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(cv.transform, false);
            RectTransform rt = (RectTransform)icon.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(504 + i * 66, -42);
            Image img = icon.GetComponent<Image>();
            if (lifeSprite != null)
            {
                img.sprite = lifeSprite;          // 6 canvas units per art pixel, like the rest of the HUD
                rt.sizeDelta = lifeSprite.rect.size * 6f;
                rt.anchoredPosition += new Vector2(0, 12);
            }
            else
            {
                rt.sizeDelta = new Vector2(48, 36);
                img.color = lifeColor;
            }
            img.raycastTarget = false;
            lifeIcons.Add(icon);
        }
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
        scoreText.text = "SCORE " + score;
        bestText.text = (inBonus ? "TIME " + Mathf.CeilToInt(Mathf.Max(0f, bonusTimer)) : "LV " + level + "/" + totalLevels) + "  BEST " + Mathf.Max(score, PlayerPrefs.GetInt(HighScoreKey, 0));
        for (int i = 0; i < lifeIcons.Count; i++) lifeIcons[i].SetActive(i < lives);
    }
}
