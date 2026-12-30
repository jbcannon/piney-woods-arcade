using TMPro;
using UnityEngine;

// Turtle Drift's settings for the shared FieldNoteCard (ready card + Esc/P pause):
// river colors, the controls line and the Field Notes. The card itself is made when the scene starts.
// The Space, click or tap that starts a run also gives the turtle its first swim (TurtleController).
public class TurtleReadyCard : MonoBehaviour
{
    [System.Serializable]
    public class FieldNote
    {
        public string title;
        [TextArea(2, 4)] public string text;
        public Sprite image;                 // empty = grey placeholder box
    }

    [Header("Look")]
    public Color cardColor = new Color32(14, 34, 64, 245);         // deep river blue
    public Color borderColor = new Color32(120, 196, 200, 255);    // pale teal edge
    public Color stripColor = new Color32(6, 18, 36, 230);         // darker bar behind the controls

    [Header("Controls strip")]
    [TextArea(2, 4)] public string howToPlay = "SPACE, CLICK OR TAP: SWIM\nDODGE THE KELP AND STAY IN BOUNDS";

    [Header("Field Notes (one per run, in order)")]
    public FieldNote[] notes =
    {
        new FieldNote { title = "BARBOUR'S MAP TURTLE",
            text = "Females grow more than twice as long as males. Their huge heads and jaws crush snails and mussels, shells and all." },
        new FieldNote { title = "SHOAL BASS",
            text = "Found only in the Apalachicola, Chattahoochee and Flint rivers. It lives in fast, rocky shoals, and the Flint is its stronghold." },
        new FieldNote { title = "RARE MUSSELS",
            text = "Flint River mussels include the endangered Gulf moccasinshell, oval pigtoe and shinyrayed pocketbook, and the threatened purple bankclimber." },
        new FieldNote { title = "BLUE HOLES",
            text = "Springs where cool, clear water from the Floridan aquifer wells up into the river. On hot summer days, striped bass crowd into them to stay cool." },
        new FieldNote { title = "GONE FISHING",
            text = "A mother mussel waves a minnow-shaped lure. When a bass bites, it gets a mouthful of baby mussels that ride its gills, then drop off somewhere new." },
    };

    FieldNoteCard card;

    void Awake()
    {
        // set everything before the card's Start builds it
        var go = new GameObject("FieldNoteCard");
        card = go.AddComponent<FieldNoteCard>();
        card.gameTitle = "TURTLE DRIFT";
        card.controls = howToPlay;
        card.clickStarts = true;             // so phones can start with a tap
        card.cardColor = cardColor;
        card.borderColor = borderColor;
        card.stripColor = stripColor;

        card.notes = new FieldNoteCard.FieldNote[notes.Length];
        for (int i = 0; i < notes.Length; i++)
            card.notes[i] = new FieldNoteCard.FieldNote { title = notes[i].title, text = notes[i].text, image = notes[i].image };

        var any = GetComponentInChildren<TMP_Text>(true);
        if (any != null) card.font = any.font;
    }

    void Update()
    {
        card.pauseAllowed = !ScoreManager.instance.IsGameOver;   // no pause card over the Game Over panel
    }
}
