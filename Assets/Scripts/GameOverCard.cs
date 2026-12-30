using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The game over card for every game: score, best, and two top 10 lists.
//     GameOverCard.Show("TurtleDrift", "GAME OVER", score);
// End bonuses can be passed too (Dove Hunt): the score counts up through them first, Space skips ahead.
// It saves the score (HighScores), then builds itself. A run that makes the top 10 asks for a name first:
// the last name typed is already filled in, so Enter keeps it, or typing starts a new one. Colors and font come from the game's
// FieldNoteCard, so each game keeps its own look. Space plays again, Q goes to the main menu,
// and the two signs work with a click or tap.
// ALL-TIME TOP 10 is the online list (OnlineLeaderboard), or OFFLINE without internet.
public class GameOverCard : MonoBehaviour
{
    const float W = 1560f, H = 960f, BORDER = 12f;
    const float KeyDelay = 0.8f;             // so a player still mashing Space sees the score first
    const float RowTop = 398f, RowStep = 42f;    // rows, measured down from the top of the screen (1080 high)

    static readonly Color Cream = new Color32(255, 248, 230, 255);
    static readonly Color Gold = new Color32(243, 212, 122, 255);
    static readonly Color Sage = new Color32(168, 196, 140, 255);
    static readonly Color Highlight = new Color32(243, 212, 122, 50);

    TMP_FontAsset font;
    Transform card;                          // where new boxes and texts go
    float shownAt;
    string game;
    int place;

    // score count-up
    TMP_Text scoreText, lineText;
    bool counting, skip;

    // name entry
    GameObject entry;
    TMP_Text nameText, hintText;
    string typed = "";
    bool untouched;                          // still showing the remembered name
    bool leaving;

    // One end bonus. The score passed to Show already includes it.
    public class Bonus
    {
        public string label;
        public int points;
        public System.Action onStart;        // optional, like a sound
        public Bonus(string label, int points, System.Action onStart = null) { this.label = label; this.points = points; this.onStart = onStart; }
    }

    // extra: an optional short line under the score, like "FOSSILS FOUND 6/20"
    public static GameOverCard Show(string game, string title, int score, string extra = "", List<Bonus> bonuses = null)
    {
        bool newBest = score > HighScores.Best(game);
        int place = HighScores.Add(game, score);

        var go = new GameObject("GameOverCard", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var c = go.AddComponent<GameOverCard>();
        c.Build(game, title, score, newBest, place, extra, bonuses);
        return c;
    }

    void Update()
    {
        if (Time.unscaledTime - shownAt < KeyDelay) return;
        if (counting)
        {
            if (GameKeys.Pressed(GameKeys.PlayAgain) || Input.GetMouseButtonDown(0)) skip = true;
            return;
        }
        if (entry != null) { TypeName(); return; }
        if (GameKeys.Pressed(GameKeys.PlayAgain)) PlayAgain();
        else if (GameKeys.Pressed(GameKeys.Quit)) MainMenu();
    }

    void OnDestroy() { GameKeys.Typing = false; }

    // ---------- typing a name ----------

    void AskName()
    {
        GameKeys.Typing = true;
        typed = HighScores.PlayerName;
        untouched = typed.Length > 0;

        Transform root = card;
        entry = MakeGroup("NameEntry");
        card = entry.transform;
        MakeText("YOU MADE THE TOP 10!", 32, Sage, 0, 410, 1400, TextAlignmentOptions.Center);
        MakeText("TYPE YOUR NAME", 32, Cream, 0, 480, 1400, TextAlignmentOptions.Center);
        MakeBox(card, 0, 590, 760, 120, Gold);
        MakeBox(card, 0, 590, 744, 104, new Color32(20, 14, 10, 255));
        nameText = MakeText("", 56, Gold, 0, 590, 740, TextAlignmentOptions.Center);
        hintText = MakeText("", 24, Sage, 0, 700, 1400, TextAlignmentOptions.Center);
        MakeText("EVERYONE CAN SEE THIS NAME ONLINE", 24, new Color(1f, 1f, 1f, 0.5f), 0, 740, 1400, TextAlignmentOptions.Center);
        MakeSign("ENTER: SAVE", 0, 830, SaveName);
        card = root;
        ShowHint();
        ShowName();
    }

    void ShowHint()
    {
        hintText.color = Sage;
        hintText.text = untouched ? "ENTER KEEPS THIS NAME, OR TYPE A NEW ONE"
                                  : "UP TO " + HighScores.NameLength + " LETTERS AND NUMBERS";
    }

    void ShowName()
    {
        bool cursor = typed.Length < HighScores.NameLength && Time.unscaledTime % 1f < 0.5f;
        // the invisible underscore keeps the name from jumping when the cursor blinks
        nameText.text = typed + (typed.Length >= HighScores.NameLength ? "" : cursor ? "_" : "<alpha=#00>_");
    }

    void TypeName()
    {
        foreach (char raw in Input.inputString)
        {
            if (raw == '\n' || raw == '\r') { SaveName(); return; }
            if (raw == '\b')
            {
                if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1);
                untouched = false;
                ShowHint();
                continue;
            }
            char c = char.ToUpperInvariant(raw);
            bool letter = (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
            if (!letter && c != ' ') continue;
            if (c == ' ' && (untouched || typed.Length == 0)) continue;   // still mashing Space from the game
            if (untouched) { typed = ""; untouched = false; }             // the first letter starts a new name
            if (typed.Length < HighScores.NameLength) typed += c;
            ShowHint();
        }
        ShowName();
    }

    void SaveName()
    {
        if (entry == null) return;
        string playerName = typed.Trim();
        if (!NameFilter.IsOk(playerName))
        {
            typed = "";
            untouched = false;
            hintText.color = Gold;
            hintText.text = "TRY ANOTHER NAME";
            return;
        }
        if (playerName.Length > 0) HighScores.PlayerName = playerName;
        HighScores.SetName(game, place, playerName);   // the online list will be sent this same name
        GameKeys.Typing = false;
        Destroy(entry);
        entry = null;
        shownAt = Time.unscaledTime;
        ShowLists();
    }

    void PlayAgain() { Leave(SceneManager.GetActiveScene().name); }
    void MainMenu() { Leave("MainMenu"); }

    void Leave(string scene)
    {
        if (leaving) return;
        leaving = true;
        SceneManager.LoadScene(scene);
    }

    // ---------- building the UI ----------

    void Build(string game, string title, int score, bool newBest, int place, string extra, List<Bonus> bonuses)
    {
        this.game = game;
        this.place = place;
        shownAt = Time.unscaledTime;
        var look = FindFirstObjectByType<FieldNoteCard>();
        Color cardColor = look != null ? look.cardColor : new Color32(30, 22, 16, 245);
        Color borderColor = look != null ? look.borderColor : new Color32(196, 164, 112, 255);
        if (look != null) font = look.font;

        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;            // over the score strip, under the field note card
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        RectTransform dim = MakeBox(transform, 0, 540, 0, 0, new Color(0f, 0f, 0f, 0.6f));
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one;
        dim.offsetMin = dim.offsetMax = Vector2.zero;
        MakeBox(transform, 0, 540, W, H, borderColor);
        card = MakeBox(transform, 0, 540, W - 2 * BORDER, H - 2 * BORDER, cardColor).parent;

        MakeText(title, 56, Cream, 0, 140, 1400, TextAlignmentOptions.Center);
        scoreText = MakeText("", 48, Gold, 0, 226, 1400, TextAlignmentOptions.Center);
        string line = newBest ? "NEW BEST!" : "BEST " + HighScores.Format(HighScores.Best(game));
        if (extra.Length > 0) line += "     " + extra;
        lineText = MakeText("", 28, Sage, 0, 288, 1440, TextAlignmentOptions.Center);
        StartCoroutine(CountUp(score, line, bonuses));
    }

    // Adds each bonus to the score on screen, then goes on to the name or the lists.
    IEnumerator CountUp(int score, string line, List<Bonus> bonuses)
    {
        if (bonuses != null && bonuses.Count > 0)
        {
            counting = true;
            int shown = score;
            foreach (Bonus b in bonuses) shown -= b.points;
            SetScore(shown);
            yield return Wait(0.6f);
            foreach (Bonus b in bonuses)
            {
                lineText.text = b.label + "  +" + HighScores.Format(b.points);
                if (!skip) b.onStart?.Invoke();
                for (float t = 0f; t < 0.8f && !skip; t += Time.unscaledDeltaTime)
                {
                    SetScore(shown + Mathf.RoundToInt(b.points * t / 0.8f));
                    yield return null;
                }
                shown += b.points;
                SetScore(shown);
                yield return Wait(0.7f);
            }
            counting = false;
            shownAt = Time.unscaledTime;         // the press that skipped doesn't also play again
        }
        SetScore(score);
        lineText.text = line;
        if (place >= 0) AskName();
        else ShowLists();
    }

    IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds && !skip; t += Time.unscaledDeltaTime) yield return null;
    }

    void SetScore(int n) { scoreText.text = "SCORE " + HighScores.Format(n); }

    void ShowLists()
    {
        MakeBox(card, 0, 580, 4, 460, new Color(1f, 1f, 1f, 0.16f));
        OnlineColumn(-390);
        LocalColumn(390, HighScores.Top(game), place);

        MakeSign("SPACE: PLAY AGAIN", -300, 904, PlayAgain);
        MakeSign("Q: MAIN MENU", 300, 904, MainMenu);
    }

    // An empty holder in the middle of the card, so its contents can be removed together.
    GameObject MakeGroup(string groupName)
    {
        var go = new GameObject(groupName, typeof(RectTransform));
        go.transform.SetParent(card, false);
        return go;
    }

    // Sends this browser's best run, then fills in the online list when it arrives.
    void OnlineColumn(float x)
    {
        MakeText("ALL-TIME TOP 10", 24, Sage, x, 360, 640, TextAlignmentOptions.Center);
        TMP_Text wait = MakeText("LOADING...", 24, new Color(1f, 1f, 1f, 0.35f), x, 590, 640, TextAlignmentOptions.Center);
        OnlineLeaderboard.Sync(game, result =>
        {
            if (this == null) return;            // the player already left this card
            if (result == null) { wait.text = "OFFLINE"; return; }
            Destroy(wait.gameObject);
            for (int i = 0; i < 10; i++)
            {
                bool used = i < result.top.Count;
                Row(x, i, used ? result.top[i].name : "", used ? HighScores.Format(result.top[i].score) : "-", used && result.top[i].you);
            }
            if (result.yourRank > 10)
                MakeText("YOUR BEST IS #" + HighScores.Format(result.yourRank), 24, Gold, x, 832, 640, TextAlignmentOptions.Center);
        });
    }

    void LocalColumn(float x, List<HighScores.Entry> scores, int place)
    {
        MakeText("YOUR TOP 10", 24, Sage, x, 360, 640, TextAlignmentOptions.Center);
        for (int i = 0; i < 10; i++)
        {
            bool used = i < scores.Count;
            Row(x, i, used ? scores[i].name : "", used ? HighScores.Format(scores[i].score) : "-", i == place);
        }
    }

    // One line of a list. Names go between the rank and the score.
    void Row(float x, int i, string playerName, string score, bool highlight)
    {
        float y = RowTop + i * RowStep + 12f;
        if (highlight) MakeBox(card, x, y, 600, RowStep, Highlight);
        Color c = highlight ? Gold : Cream;
        MakeText((i + 1).ToString(), 24, c, x - 250, y, 80, TextAlignmentOptions.Right);
        if (playerName.Length > 0) MakeText(playerName, 24, c, x - 50, y, 260, TextAlignmentOptions.Left);
        MakeText(score, 24, c, x + 170, y, 220, TextAlignmentOptions.Right);
    }

    // x = from the middle of the screen, y = down from the top (canvas units, 1920x1080)
    RectTransform MakeBox(Transform parent, float x, float y, float w, float h, Color color)
    {
        var go = new GameObject("Box", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = new Vector2(x, 540f - y);
        rt.sizeDelta = new Vector2(w, h);
        go.GetComponent<Image>().color = color;
        go.GetComponent<Image>().raycastTarget = false;
        return rt;
    }

    TMP_Text MakeText(string text, float size, Color color, float x, float y, float w, TextAlignmentOptions align)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(card, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = new Vector2(x, 540f - y);
        rt.sizeDelta = new Vector2(w, size + 20f);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    void MakeSign(string text, float x, float y, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rt = MakeBox(card, x, y, 520, 104, Color.white);
        var img = rt.GetComponent<Image>();
        img.sprite = SignSprite();
        img.type = Image.Type.Sliced;
        img.raycastTarget = true;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.navigation = new Navigation { mode = Navigation.Mode.None };   // Space must not "click" it as well
        ColorBlock colors = btn.colors;
        colors.normalColor = new Color(0.9f, 0.9f, 0.9f);
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        colors.selectedColor = colors.normalColor;
        btn.colors = colors;
        btn.onClick.AddListener(() =>
        {
            // drop focus first, so a later Space or Enter does not click the sign again
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            onClick();
        });
        MakeText(text, 24, Gold, x, y, 500, TextAlignmentOptions.Center);
    }

    // The menu's wooden sign, drawn in code (same recipe as Tools/art/draw_signs.py) so no scene needs a link to it.
    static Sprite signSprite;
    static Sprite SignSprite()
    {
        if (signSprite != null) return signSprite;
        const int n = 24;
        Color32 clear = new Color32(0, 0, 0, 0), outline = new Color32(30, 18, 12, 255), light = new Color32(126, 78, 50, 255),
                wood = new Color32(92, 53, 34, 255), shade = new Color32(58, 32, 20, 255),
                line = new Color32(243, 212, 122, 255), nail = new Color32(201, 154, 110, 255);
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)          // y = 0 is the bottom row
            for (int x = 0; x < n; x++)
            {
                int ex = Mathf.Min(x, n - 1 - x), ey = Mathf.Min(y, n - 1 - y), edge = Mathf.Min(ex, ey);
                Color32 c = wood;
                if (ex == 0 && ey == 0) c = clear;
                else if (edge == 0) c = outline;
                else if (y == n - 2) c = light;
                else if (y == 1 || x == n - 2) c = shade;
                else if (edge == 3) c = line;
                else if (ex == 5 && ey == 5) c = nail;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        // 25 pixels per unit on a 100-per-unit canvas = 4 canvas units per art pixel
        signSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 25f, 0, SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));
        return signSprite;
    }
}
