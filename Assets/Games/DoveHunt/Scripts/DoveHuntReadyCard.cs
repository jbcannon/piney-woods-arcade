using TMPro;
using UnityEngine;

// Dove Hunt's settings for the shared FieldNoteCard (ready card + Esc/P pause):
// field colors, goal and controls, the Field Notes, and the gun choice.
// The card itself is made when the scene starts. While it is open the clock, doves and music all wait.
public class DoveHuntReadyCard : MonoBehaviour
{
    [System.Serializable]
    public class FieldNote
    {
        public string title;
        [TextArea(2, 5)] public string text;
    }

    [Header("Look")]
    public Color cardColor = new Color32(58, 31, 51, 245);         // sunrise plum
    public Color borderColor = new Color32(240, 190, 140, 255);    // peach
    public Color stripColor = new Color32(28, 14, 26, 230);        // darker bar behind the controls

    [Header("How to play")]
    public string goal = "BAG {BAG} DOVES BEFORE THE CLOCK OR YOUR SHELLS RUN OUT";   // {BAG} = HUDManager bag limit
    [TextArea(2, 4)] public string howToPlay = "A/D MOVE   SHIFT RUN   MOUSE AIM\nCLICK OR SPACE SHOOT   R RELOAD   E PICK UP SHELLS";

    [Header("Field Notes (one per round, in order)")]
    public Sprite[] pictures;                // matched to the notes by position; empty = no picture
    // Two on biology, three on hunting, one on land management (fire note parked, see TODO.md). The sources for each are named in
    // the comment above it (links in TODO_ARCHIVE.md).
    public FieldNote[] notes =
    {
        // Audubon field guide (mourning dove); Columbidae = pigeons and doves
        new FieldNote { title = "DOVE OR PIGEON?",
            text = "Doves and pigeons belong to the same bird family. Male mourning doves have a blue-gray cap and a rosy chest. Females are browner." },
        // Audubon field guide; National Geographic; Montana FWP
        new FieldNote { title = "SIX FAMILIES PER YEAR",
            text = "In warm places a dove pair can raise up to six broods per year, more than any other native bird." },
        // USFWS Mourning Dove Population Status 2026; USFWS banding story; Wisconsin DNR
        new FieldNote { title = "HUNTERS HELP SCIENCE",
            text = "Biologists band tens of thousands of doves every summer. Bands that hunters report at reportband.gov show how many doves survive, which helps set safe hunting limits." },
        // 50 CFR 20.21(b) (Cornell LII); FDR Proclamation 2116 (1935, UCSB Presidency Project); USFWS 1935 news release
        new FieldNote { title = "THREE SHELLS",
            text = "When duck numbers crashed in 1935, the federal government limited bird hunters to three shells in the gun. Dove and duck hunters still follow that rule." },
        // Georgia DNR dove season news release; Georgia DNR + Georgia.gov hunter education pages
        new FieldNote { title = "DOVE SEASON",
            text = "Georgia's dove season opens in early September. Hunters may take 15 doves per day, and most must pass hunter education first." },
        // Missouri Extension; Missouri Dept. of Conservation; USDA NRCS
        new FieldNote { title = "LIFE ON THE EDGE",
            text = "Weedy field edges are full of seeds and bugs. Doves and quail feed there, and rabbits, songbirds and pollinators live there too." },
    };

    [Header("Gun choice (Up/Down or click the triangles)")]
    public Gun[] guns =
    {
        new Gun { name = "12 GAUGE", level = "EASY",   spread = 7f, pellets = 9, scoreBonus = 1f },   // bigger load, wider pattern
        new Gun { name = "20 GAUGE", level = "MEDIUM", spread = 5f, pellets = 7, scoreBonus = 1.3f },   // lighter, tighter
    };
    [System.Serializable]
    public class Gun { public string name, level; public float spread; public int pellets; public float scoreBonus = 1f; }

    // The gun picked for this round (the score manager and tally read these)
    public static string GunName { get; private set; } = "12 GAUGE";
    public static float GunBonus { get; private set; } = 1f;
    static int gunChoice = 0;                // remembered across restarts

    FieldNoteCard card;

    void Awake()
    {
        // set everything before the card's Start builds it
        var go = new GameObject("FieldNoteCard");
        card = go.AddComponent<FieldNoteCard>();
        card.gameTitle = "DOVE HUNT";
        var hud = FindFirstObjectByType<HUDManager>();
        string bag = hud != null ? hud.bagLimit.ToString() : "15";
        card.controls = "<size=22>" + goal.Replace("{BAG}", bag) + "\n" + howToPlay + "</size>";   // three lines, so a bit smaller
        card.clickStarts = true;
        card.cardColor = cardColor;
        card.borderColor = borderColor;
        card.stripColor = stripColor;

        card.notes = new FieldNoteCard.FieldNote[notes.Length];
        for (int i = 0; i < notes.Length; i++)
        {
            Sprite pic = pictures != null && i < pictures.Length ? pictures[i] : null;
            card.notes[i] = new FieldNoteCard.FieldNote { title = notes[i].title, text = notes[i].text, image = pic };
        }

        // gun choice (the score bonus stays a surprise for the tally)
        card.choices = new string[guns.Length];
        for (int i = 0; i < guns.Length; i++) card.choices[i] = guns[i].name + " (" + guns[i].level + ")";
        card.choice = gunChoice;
        card.onChoice = i => { gunChoice = i; UseGun(); DoveHuntAudio.Instance?.Pump(); };
        UseGun();

        var any = GetComponentInChildren<TMP_Text>(true);
        if (any != null) card.font = any.font;
    }

    void Update()
    {
        card.pauseAllowed = GameOverManager.Instance == null || !GameOverManager.Instance.IsOver;
    }

    // Sets the shotgun's spread and pellet count for the chosen gun.
    void UseGun()
    {
        if (guns.Length == 0) return;
        Gun g = guns[gunChoice % guns.Length];
        GunName = g.name;
        GunBonus = g.scoreBonus;
        var gun = FindFirstObjectByType<GunController>();
        if (gun != null) { gun.spreadAngle = g.spread; gun.pelletCount = g.pellets; }
    }
}
