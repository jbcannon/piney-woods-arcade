using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// The online top 10 (Unity Gaming Services > Leaderboards), shared by every game.
//     OnlineLeaderboard.Sync("TurtleDrift", result => { ... });
// Sends this browser's best run, then gets the top 10. result is null when there's no internet.
// GameOverCard does this after every run, so a game only needs a board with the right id (see BoardId).
//
// Each browser is one anonymous player: no account, no email, only a random id. The board keeps that
// player's best score, so there is one row per browser. The name is stored along with the score.
// Uses plain web requests, so no package is needed and the web build stays small.
// Boards are managed at cloud.unity.com > Leaderboards (scores can be deleted there).
public class OnlineLeaderboard : MonoBehaviour
{
    public class Row
    {
        public string name;
        public int score;
        public bool you;
    }

    public class Result
    {
        public List<Row> top = new List<Row>();
        public int yourRank;                 // 1 = first, 0 = not on the board yet
    }

    const string ProjectId = "bd9ac3f3-5202-448d-9b50-ea248ffcf3bb";      // not a secret: every build contains it
    const string AuthUrl = "https://player-auth.services.api.unity.com/v1/authentication/";
    const string BoardUrl = "https://leaderboards.services.api.unity.com/v1/projects/" + ProjectId + "/leaderboards/";
    const string SessionKey = "OnlineSession";
    const string NoName = "ANONYMOUS";
    const int Timeout = 10;                  // seconds before giving up on a request

    static OnlineLeaderboard runner;         // survives scene changes, so a score still gets sent after a quick Space
    static bool busy;
    static string token = "", playerId = "";
    static float tokenEnds;

    // "TurtleDrift" -> "turtle-drift"
    static string BoardId(string game)
    {
        var id = new StringBuilder();
        foreach (char c in game)
        {
            if (char.IsUpper(c) && id.Length > 0) id.Append('-');
            id.Append(char.ToLowerInvariant(c));
        }
        return id.ToString();
    }

    public static void Sync(string game, Action<Result> done)
    {
        if (runner == null)
        {
            busy = false;
            runner = new GameObject("OnlineLeaderboard").AddComponent<OnlineLeaderboard>();
            DontDestroyOnLoad(runner.gameObject);
        }
        runner.StartCoroutine(runner.DoSync(game, done));
    }

    IEnumerator DoSync(string game, Action<Result> done)
    {
        while (busy) yield return null;      // one at a time
        busy = true;
        Result result = null;

        yield return SignIn();
        if (token.Length > 0)
        {
            string scores = BoardUrl + BoardId(game) + "/scores";
            int rank = 0;
            string reply = null;

            // the best run on this browser: also catches up on one played without internet
            List<HighScores.Entry> mine = HighScores.Top(game);
            if (mine.Count > 0)
            {
                string body = "{\"score\":" + mine[0].score + ",\"metadata\":{\"name\":\"" + Clean(mine[0].name) + "\"}}";
                yield return Send(scores + "/players/" + playerId, body, r => reply = r);
                if (reply != null) rank = JsonUtility.FromJson<ScoreJson>(reply).rank + 1;
            }

            yield return Send(scores + "?limit=10&includeMetadata=true", null, r => reply = r);
            if (reply != null)
            {
                result = new Result { yourRank = rank };
                PageJson page = JsonUtility.FromJson<PageJson>(reply);
                if (page.results != null)
                    foreach (ScoreJson s in page.results)
                        result.top.Add(new Row { name = Clean(s.metadata != null ? s.metadata.name : ""), score = (int)s.score, you = s.playerId == playerId });
            }
        }

        busy = false;
        done?.Invoke(result);
    }

    // The first time makes a new anonymous player. After that, the saved session brings the same one back.
    IEnumerator SignIn()
    {
        if (token.Length > 0 && Time.realtimeSinceStartup < tokenEnds) yield break;
        token = "";

        string session = PlayerPrefs.GetString(SessionKey, "");
        string reply = null;
        long code = 0;
        if (session.Length > 0)
        {
            yield return Send(AuthUrl + "session-token", "{\"sessionToken\":\"" + session + "\"}", r => reply = r, c => code = c);
            // only start over if the server turned the session down, not when the internet is out
            if (reply == null && (code < 400 || code >= 500 || code == 429)) yield break;
        }
        if (reply == null) yield return Send(AuthUrl + "anonymous", "{}", r => reply = r);
        if (reply == null) yield break;

        SignInJson s = JsonUtility.FromJson<SignInJson>(reply);
        if (string.IsNullOrEmpty(s.idToken)) yield break;
        token = s.idToken;
        playerId = s.userId;
        tokenEnds = Time.realtimeSinceStartup + s.expiresIn - 60f;
        PlayerPrefs.SetString(SessionKey, s.sessionToken);
        PlayerPrefs.Save();
    }

    // body = null reads (GET), otherwise it sends (POST). The reply is null if it didn't work.
    IEnumerator Send(string url, string body, Action<string> done, Action<long> status = null)
    {
        using (var web = new UnityWebRequest(url, body == null ? "GET" : "POST"))
        {
            web.downloadHandler = new DownloadHandlerBuffer();
            if (body != null)
            {
                web.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                web.SetRequestHeader("Content-Type", "application/json");
            }
            if (token.Length > 0) web.SetRequestHeader("Authorization", "Bearer " + token);
            else web.SetRequestHeader("ProjectId", ProjectId);
            web.timeout = Timeout;
            yield return web.SendWebRequest();

            bool ok = web.result == UnityWebRequest.Result.Success;
            if (!ok)
            {
                Debug.LogWarning("Online top 10: " + web.error + " (" + url + ")");
                if (web.responseCode == 401) token = "";       // sign in again next time
            }
            status?.Invoke(web.responseCode);
            done(ok ? web.downloadHandler.text : null);
        }
    }

    // Names come back from the internet, so check them again: only letters, numbers and spaces, short, not rude.
    static string Clean(string raw)
    {
        var name = new StringBuilder();
        foreach (char r in raw ?? "")
        {
            char c = char.ToUpperInvariant(r);
            if (((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == ' ') && name.Length < HighScores.NameLength) name.Append(c);
        }
        string s = name.ToString().Trim();
        return s.Length > 0 && NameFilter.IsOk(s) ? s : NoName;
    }

    // ---------- what the server sends ----------
    [Serializable] class SignInJson { public string idToken = "", sessionToken = "", userId = ""; public float expiresIn = 0f; }
    [Serializable] class PageJson { public ScoreJson[] results = null; }
    [Serializable] class ScoreJson { public string playerId = ""; public int rank = 0; public double score = 0; public MetaJson metadata = null; }
    [Serializable] class MetaJson { public string name = ""; }
}
