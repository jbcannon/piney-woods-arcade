using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Put on each game sign (button) in the main menu.
//  - Coming Soon checked: grey sign, grey text and icon, can't be clicked.
//    Hovering shows a small "COMING SOON" sign on top of it.
//  - Unchecked: brown sign, gold text and icon, clickable. Your best score shows along the bottom.
// The name is shown in capitals, one word per line ("Turtle Drift" -> TURTLE / DRIFT).
// The button's On Click (SceneLoader.LoadScene) still does the loading.
// Sign sprites for normal / hover / pressed / grey are set on the Button (Transition = Sprite Swap).
public class MenuGameButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public string gameName = "Turtle Drift";
    public bool comingSoon = false;
    [Tooltip("The icon Image on this sign (child named Icon).")]
    public Image icon;
    public Color readyColor = new Color32(243, 212, 122, 255);   // cream
    public Color soonColor = new Color32(138, 132, 144, 255);    // grey

    [Header("Coming Soon pop-up")]
    public Vector2 popupSize = new Vector2(480, 120);
    public float popupFontSize = 32;

    private GameObject popup;

    void Start()
    {
        Button button = GetComponent<Button>();
        TextMeshProUGUI label = GetComponentInChildren<TextMeshProUGUI>();
        Color c = comingSoon ? soonColor : readyColor;

        button.interactable = !comingSoon;
        label.text = gameName.ToUpper().Replace(" ", "\n");
        label.color = c;
        if (icon != null)
        {
            icon.color = c;
            icon.rectTransform.sizeDelta = icon.sprite.rect.size * 6f;   // 6 canvas units = 1 art pixel
        }

        if (comingSoon) popup = BuildPopup(label.font);
        else ShowBest(label);
    }

    // "BEST 9,400" along the bottom of the sign; the name and icon move up to make room.
    // Nothing shows until the game has a score.
    void ShowBest(TextMeshProUGUI label)
    {
        int best = HighScores.Best(ScoreName());
        if (best <= 0) return;

        Vector2 up = new Vector2(0f, 24f);
        label.rectTransform.anchoredPosition += up;
        if (icon != null) icon.rectTransform.anchoredPosition += up;

        GameObject go = new GameObject("Best", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(transform, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchoredPosition = new Vector2(0f, -70f);
        rt.sizeDelta = new Vector2(560f, 40f);
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.font = label.font;
        text.fontSize = 24f;
        text.text = "BEST " + HighScores.Format(best);
        text.color = new Color32(255, 248, 230, 255);   // cream
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }

    // The name each game saves its scores under.
    string ScoreName()
    {
        string n = gameName.Replace(" ", "");
        if (n == "DiamondBack") return "Diamondback";
        if (n == "PocketGopherDig") return "PocketGopher";
        return n;
    }

    // A small brown sign (same art as the playable signs) with "COMING SOON" on it, hidden until hover
    GameObject BuildPopup(TMP_FontAsset font)
    {
        GameObject sign = new GameObject("ComingSoonPopup", typeof(RectTransform), typeof(Image));
        sign.transform.SetParent(transform, false);
        ((RectTransform)sign.transform).sizeDelta = popupSize;
        Image img = sign.GetComponent<Image>();
        img.sprite = GetComponent<Image>().sprite;     // the brown sign sprite
        img.type = Image.Type.Sliced;
        img.raycastTarget = false;                     // don't block the mouse

        GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(sign.transform, false);
        RectTransform trt = (RectTransform)textObj.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.sizeDelta = Vector2.zero;
        TextMeshProUGUI text = textObj.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = popupFontSize;
        text.text = "COMING SOON";
        text.color = readyColor;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        sign.SetActive(false);
        return sign;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (popup != null) popup.SetActive(true);
    }

    public void OnPointerExit(PointerEventData e)
    {
        if (popup != null) popup.SetActive(false);
    }
}
