using System.Text;

// Keeps rude names off the score lists. NameFilter.IsOk("SANDY") is true for a name that can be used.
// Catches common tricks too: numbers for letters (4 = A), spaces between letters, repeated letters.
// To block another word, add it to one of the two lists (small letters, no spaces).
public static class NameFilter
{
    // Blocked anywhere in a name
    static readonly string[] Anywhere =
    {
        "fuck", "fuk", "fck", "shit", "bitch", "cunt", "nigger", "nigga", "faggot", "asshole", "jackass", "dumbass",
        "whore", "slut", "penis", "vagina", "dildo", "pussy", "jizz", "boob", "porn", "piss", "twat", "bastard",
        "retard", "rapist", "molest", "tranny", "nazi", "hitler", "blowjob",
    };

    // Blocked only as a whole word, because they hide inside good names (BASS, GRAPE, WOODCOCK, TITMOUSE, RACCOON)
    static readonly string[] WholeWord =
    {
        "ass", "asses", "cock", "cocks", "dick", "dicks", "tit", "tits", "titty", "cum", "fag", "fags", "rape", "raped",
        "anal", "anus", "sex", "sexy", "wank", "wanker", "crap", "spic", "chink", "gook", "kike", "coon", "coons",
        "dyke", "homo", "negro", "pedo", "kkk", "balls", "nut sack", "nutsack",
    };

    public static bool IsOk(string name)
    {
        // 1 can stand for I or L, so try both
        return Check(Plain(name, 'i')) && Check(Plain(name, 'l'));
    }

    static bool Check(string name)
    {
        string joined = name.Replace(" ", "");       // "a s s" -> "ass"
        string single = LimitRepeats(joined, 1);     // "fuuuck" -> "fuck"
        string twice = LimitRepeats(joined, 2);      // "asssshole" -> "asshole"
        foreach (string w in Anywhere)
            if (joined.Contains(w) || single.Contains(w) || twice.Contains(w)) return false;
        foreach (string w in WholeWord)
        {
            if (joined == w) return false;
            foreach (string part in name.Split(' '))
                if (part == w) return false;
        }
        return true;
    }

    // Small letters, with look-alike numbers turned into letters
    static string Plain(string name, char one)
    {
        var sb = new StringBuilder();
        foreach (char c in name.ToLowerInvariant())
            sb.Append(c switch { '0' => 'o', '1' => one, '3' => 'e', '4' => 'a', '5' => 's', '7' => 't', '8' => 'b', '9' => 'g', _ => c });
        return sb.ToString();
    }

    // Shortens runs of the same letter to at most this many
    static string LimitRepeats(string s, int most)
    {
        var sb = new StringBuilder();
        int run = 0;
        for (int i = 0; i < s.Length; i++)
        {
            run = i > 0 && s[i] == s[i - 1] ? run + 1 : 1;
            if (run <= most) sb.Append(s[i]);
        }
        return sb.ToString();
    }
}
