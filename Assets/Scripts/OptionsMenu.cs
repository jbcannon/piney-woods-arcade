using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Options sign on the main menu: Music and Sound FX volume (0-100% in 10% steps), saved in AudioPrefs
// for every game. Builds itself: when the MainMenu scene loads it adds a small wooden OPTIONS sign in
// the bottom-left corner of the menu's Canvas, styled like the game signs. No scene setup needed.
//
// Panel controls: click - and +, or Up/Down to pick a row and Left/Right to change it.
// Esc, Enter or the DONE sign closes it. M and N still mute music / sound anywhere.
public class OptionsMenu : MonoBehaviour
{
    const string MenuScene = "MainMenu";
    static readonly Color Gold = new Color32(243, 212, 122, 255);
    static readonly Color Dim = new Color32(110, 80, 56, 255);
    static readonly Color Shade = new Color(0.06f, 0.13f, 0.09f, 0.8f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => { if (scene.name == MenuScene) Attach(); };
        if (SceneManager.GetActiveScene().name == MenuScene) Attach();   // started on the menu
    }

    static void Attach()
    {
        var label = FindAnyObjectByType<VersionLabel>();                  // sits on the menu's Canvas
        Canvas canvas = label != null ? label.GetComponentInParent<Canvas>() : FindAnyObjectByType<Canvas>();
        if (canvas != null && canvas.GetComponent<OptionsMenu>() == null) canvas.gameObject.AddComponent<OptionsMenu>();
    }

    TMP_FontAsset font;
    Button template;            // a game sign, to copy its wooden look
    GameObject panel;
    Image[][] pips = new Image[2][];
    TMP_Text[] rowLabels = new TMP_Text[2];
    TMP_Text muteHint;
    int row;

    void Start()
    {
        var anyText = GetComponentInChildren<TMP_Text>(true);
        if (anyText != null) font = anyText.font;
        template = GetComponentInChildren<Button>(true);

        // the small sign that opens the panel
        Button open = MakeSign(transform, "OPTIONS", new Vector2(0, 0), new Vector2(40, 30), new Vector2(330, 90), 30);
        open.onClick.AddListener(() => Show(true));

        BuildPanel();
        Show(false);
    }

    Button MakeSign(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize)
    {
        var go = new GameObject(text + "Sign", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        var btn = go.GetComponent<Button>();
        if (template != null)
        {
            var t = template.GetComponent<Image>();
            img.sprite = t.sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = t.pixelsPerUnitMultiplier;
            btn.transition = template.transition;
            btn.spriteState = template.spriteState;
            btn.colors = template.colors;
        }
        else img.color = new Color32(92, 53, 34, 255);
        MakeText(go.transform, text, Vector2.zero, size, fontSize, TextAlignmentOptions.Center).raycastTarget = false;
        return btn;
    }

    TMP_Text MakeText(Transform parent, string text, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = text;
        t.fontSize = fontSize;
        t.color = Gold;
        t.alignment = align;
        return t;
    }

    void BuildPanel()
    {
        // dark full-screen shade (blocks clicks on the game signs), with a big sign in the middle
        panel = new GameObject("OptionsPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(transform, false);
        var prt = (RectTransform)panel.transform;
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = Vector2.one;
        prt.offsetMin = prt.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = Shade;

        Button board = MakeSign(panel.transform, "", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 640), 30);
        board.transition = Selectable.Transition.None;    // just the wooden background
        board.interactable = false;
        Transform b = board.transform;

        MakeText(b, "OPTIONS", new Vector2(0, 240), new Vector2(1100, 70), 52, TextAlignmentOptions.Center);
        string[] names = { "MUSIC", "SOUND FX" };
        for (int r = 0; r < 2; r++)
        {
            int rr = r;
            float y = 110 - r * 130;
            rowLabels[r] = MakeText(b, names[r], new Vector2(-340, y), new Vector2(360, 60), 34, TextAlignmentOptions.Left);
            Button minus = MakeSign(b, "-", new Vector2(0.5f, 0.5f), new Vector2(-90, y), new Vector2(70, 70), 40);
            minus.onClick.AddListener(() => { row = rr; Change(rr, -1); });
            Button plus = MakeSign(b, "+", new Vector2(0.5f, 0.5f), new Vector2(450, y), new Vector2(70, 70), 40);
            plus.onClick.AddListener(() => { row = rr; Change(rr, 1); });
            pips[r] = new Image[10];
            for (int i = 0; i < 10; i++)
            {
                var pip = new GameObject("Pip", typeof(RectTransform), typeof(Image));
                pip.transform.SetParent(b, false);
                var rt = (RectTransform)pip.transform;
                rt.anchoredPosition = new Vector2(45 + i * 36, y);
                rt.sizeDelta = new Vector2(26, 48);
                pip.GetComponent<Image>().raycastTarget = false;
                pips[r][i] = pip.GetComponent<Image>();
            }
        }
        muteHint = MakeText(b, "", new Vector2(0, -170), new Vector2(1100, 50), 24, TextAlignmentOptions.Center);
        Button done = MakeSign(b, "DONE", new Vector2(0.5f, 0.5f), new Vector2(0, -250), new Vector2(260, 80), 30);
        done.onClick.AddListener(() => Show(false));
    }

    void Show(bool on)
    {
        panel.SetActive(on);
        panel.transform.SetAsLastSibling();
        if (on) Refresh();
    }

    // Steps of 10%.
    void Change(int r, int dir)
    {
        float v = r == 0 ? AudioPrefs.MusicVolume : AudioPrefs.SfxVolume;
        v = Mathf.Clamp(Mathf.Round(v * 10f) + dir, 0f, 10f) / 10f;
        if (r == 0) { AudioPrefs.MusicVolume = v; if (v > 0f) AudioPrefs.MusicMuted = false; }
        else { AudioPrefs.SfxVolume = v; if (v > 0f) AudioPrefs.SfxMuted = false; }
        Refresh();
    }

    void Refresh()
    {
        for (int r = 0; r < 2; r++)
        {
            bool muted = r == 0 ? AudioPrefs.MusicMuted : AudioPrefs.SfxMuted;
            int level = Mathf.RoundToInt((r == 0 ? AudioPrefs.MusicVolume : AudioPrefs.SfxVolume) * 10f);
            for (int i = 0; i < 10; i++) pips[r][i].color = i < level && !muted ? Gold : Dim;
            rowLabels[r].text = (row == r ? "> " : "  ") + (r == 0 ? "MUSIC" : "SOUND FX");
        }
        muteHint.text = "M  MUSIC " + (AudioPrefs.MusicMuted ? "OFF" : "ON") +
                        "     N  SOUND " + (AudioPrefs.SfxMuted ? "OFF" : "ON");
    }

    void Update()
    {
        if (panel == null || !panel.activeSelf) return;
        if (GameKeys.Pressed(GameKeys.Up)) row = 0;
        if (GameKeys.Pressed(GameKeys.Down)) row = 1;
        if (GameKeys.Pressed(GameKeys.Left)) Change(row, -1);
        if (GameKeys.Pressed(GameKeys.Right)) Change(row, 1);
        if (GameKeys.Pressed(GameKeys.Pause) || Input.GetKeyDown(KeyCode.Return)) { Show(false); return; }
        Refresh();      // cheap; also picks up M / N presses
    }
}
