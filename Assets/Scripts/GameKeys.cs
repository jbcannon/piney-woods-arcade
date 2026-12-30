using UnityEngine;

// Every key the games use, in one place. Change a key here and it changes in every game
// that uses it. Each action can have several keys (for example arrows and WASD).
//
// In a game script, instead of Input.GetKeyDown(KeyCode.Escape), write:
//     if (GameKeys.Pressed(GameKeys.Pause)) ...
//
// Shared keys come first. Keys only one game uses go in that game's section below.
public static class GameKeys
{
    // ---- shared by all games ----
    public static readonly KeyCode[] Pause = { KeyCode.Escape, KeyCode.P };
    public static readonly KeyCode[] Up = { KeyCode.UpArrow, KeyCode.W };
    public static readonly KeyCode[] Down = { KeyCode.DownArrow, KeyCode.S };
    public static readonly KeyCode[] Left = { KeyCode.LeftArrow, KeyCode.A };
    public static readonly KeyCode[] Right = { KeyCode.RightArrow, KeyCode.D };
    public static readonly KeyCode[] PlayAgain = { KeyCode.Space };
    public static readonly KeyCode[] Quit = { KeyCode.Q };        // back to the main menu
    public static readonly KeyCode[] Mute = { KeyCode.M };        // music on / off (MusicManager)
    public static readonly KeyCode[] MuteSfx = { KeyCode.N };     // sound effects on / off (MusicManager)

    // ---- per game (add a section when a game needs its own keys) ----
    // Diamondback: uses only the shared keys.

    // Turtle Drift
    public static readonly KeyCode[] Swim = { KeyCode.Space };    // a click or tap works too

    // Pocket Gopher
    public static readonly KeyCode[] Kick = { KeyCode.Space };

    // Dove Hunt
    public static readonly KeyCode[] Shoot = { KeyCode.Space };   // a click works too
    public static readonly KeyCode[] Reload = { KeyCode.R };
    public static readonly KeyCode[] PickUp = { KeyCode.E };
    public static readonly KeyCode[] Run = { KeyCode.LeftShift, KeyCode.RightShift };

    // True while the player is typing a name: letters like M, N, P and Q must not act as shortcuts.
    public static bool Typing;

    // True on the frame any of these keys goes down.
    public static bool Pressed(KeyCode[] keys)
    {
        if (Typing) return false;
        foreach (KeyCode k in keys)
            if (Input.GetKeyDown(k)) return true;
        return false;
    }

    // True while any of these keys is held.
    public static bool Held(KeyCode[] keys)
    {
        if (Typing) return false;
        foreach (KeyCode k in keys)
            if (Input.GetKey(k)) return true;
        return false;
    }
}
