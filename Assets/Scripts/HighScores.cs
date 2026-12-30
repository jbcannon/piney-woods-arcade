using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Best score and top 10 list for every game, saved in PlayerPrefs (this browser or computer only).
//   HighScores.Best("TurtleDrift")            the best score so far
//   HighScores.Add("TurtleDrift", score)      saves a finished run; gives its place in the top 10 (0 = first), or -1
//   HighScores.SetName("TurtleDrift", place, "SANDY")   puts a name on that run
//   HighScores.Top("TurtleDrift")             the list, best first
//   HighScores.PlayerName                     the last name typed, in any game
public static class HighScores
{
    public struct Entry
    {
        public int score;
        public string name;                  // "" = no name
    }

    public const int NameLength = 10;
    const int ListSize = 10;
    const string ScaleKey = "ScoreScale";

    static string BestKey(string game) => "HighScore_" + game;
    static string TopKey(string game) => "TopScores_" + game;

    public static int Best(string game) => PlayerPrefs.GetInt(BestKey(game), 0);

    public static string PlayerName
    {
        get => PlayerPrefs.GetString("PlayerName", "");
        set { PlayerPrefs.SetString("PlayerName", value); PlayerPrefs.Save(); }
    }

    // Saved as "9400:SANDY,8800:,7100:BOB" (names only have letters, numbers and spaces)
    public static List<Entry> Top(string game)
    {
        var list = new List<Entry>();
        foreach (string s in PlayerPrefs.GetString(TopKey(game), "").Split(','))
        {
            string[] parts = s.Split(':');
            if (int.TryParse(parts[0], out int n)) list.Add(new Entry { score = n, name = parts.Length > 1 ? parts[1] : "" });
        }
        // no list yet, but a best score from before the list existed: start with that
        if (list.Count == 0 && Best(game) > 0) list.Add(new Entry { score = Best(game), name = "" });
        return list;
    }

    public static int Add(string game, int score)
    {
        if (score <= 0) return -1;
        List<Entry> list = Top(game);
        int place = 0;
        while (place < list.Count && list[place].score >= score) place++;   // a tie goes below the older score
        if (place < ListSize)
        {
            list.Insert(place, new Entry { score = score, name = "" });
            if (list.Count > ListSize) list.RemoveAt(ListSize);
            SaveTop(game, list);
        }
        if (score > Best(game)) PlayerPrefs.SetInt(BestKey(game), score);
        PlayerPrefs.Save();
        return place < ListSize ? place : -1;
    }

    public static void SetName(string game, int place, string playerName)
    {
        List<Entry> list = Top(game);
        if (place < 0 || place >= list.Count) return;
        list[place] = new Entry { score = list[place].score, name = playerName };
        SaveTop(game, list);
        PlayerPrefs.Save();
    }

    static void SaveTop(string game, List<Entry> list)
    {
        var parts = new List<string>();
        foreach (Entry e in list) parts.Add(e.score + ":" + e.name);
        PlayerPrefs.SetString(TopKey(game), string.Join(",", parts));
    }

    // 9400 -> "9,400"
    public static string Format(int score) => score.ToString("N0", CultureInfo.InvariantCulture);

    // Points got bigger in two games so scores are closer in size across the arcade.
    // Runs once per player and raises their saved best score to match.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ScaleOldScores()
    {
        if (PlayerPrefs.GetInt(ScaleKey, 1) >= 2) return;
        PlayerPrefs.SetInt(BestKey("TurtleDrift"), Best("TurtleDrift") * 100);
        PlayerPrefs.SetInt(BestKey("Diamondback"), Best("Diamondback") * 10);
        PlayerPrefs.SetInt(ScaleKey, 2);
        PlayerPrefs.Save();
    }
}
