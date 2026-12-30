using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Ends a Dove Hunt round (clock ran out, bag full, or out of shells): stops everything, then shows
// the shared GameOverCard, which counts the end bonuses into the score.
public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance;

    public float cardDelay = 1f;             // see the last bird fall before the card shows

    private bool gameOver = false;
    public bool IsOver => gameOver;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void TriggerGameOver()
    {
        if (gameOver) return;
        gameOver = true;

        DoveHuntScoreManager.Instance?.StopClock();
        bool bagFull = HUDManager.Instance != null && HUDManager.Instance.GetKills() >= HUDManager.Instance.bagLimit;
        DoveHuntAudio.Instance?.RoundOver(bagFull);

        // Stop spawning doves
        DoveSpawner spawner = FindFirstObjectByType<DoveSpawner>();
        if (spawner != null) spawner.StopSpawning();

        StartCoroutine(ShowCard());
    }

    private IEnumerator ShowCard()
    {
        // The wait also lets the last dove's points land (a full bag ends the round
        // just before the score manager hears about that kill)
        yield return new WaitForSeconds(cardDelay);

        DoveHuntScoreManager sm = DoveHuntScoreManager.Instance;
        HUDManager hud = HUDManager.Instance;

        var bonuses = new List<GameOverCard.Bonus>();
        Add(bonuses, "LIMIT BAGGED!", sm.GetBagBonus());
        Add(bonuses, "TIME LEFT " + DoveHuntScoreManager.FormatTime(sm.GetTimeLeft()), sm.GetTimeBonus());
        Add(bonuses, "SHELLS LEFT " + sm.GetShellsLeft(), sm.GetAmmoBonus());
        Add(bonuses, DoveHuntReadyCard.GunName + " BONUS x" + DoveHuntReadyCard.GunBonus.ToString("0.##"), sm.GetGunBonus(),
            () => DoveHuntAudio.Instance?.PowerUp());

        string title = sm.BagFull() ? "LIMIT BAGGED!" : "ROUND OVER";
        GameOverCard.Show("DoveHunt", title, sm.GetFinalScore(), "DOVES " + hud.GetKills() + "/" + hud.bagLimit, bonuses);
    }

    private static void Add(List<GameOverCard.Bonus> list, string label, int points, System.Action onStart = null)
    {
        if (points > 0) list.Add(new GameOverCard.Bonus(label, points, onStart));
    }
}
