using UnityEngine;

/// <summary>可以改键的游戏动作（顺序 = 设置面板里的行顺序）。</summary>
public enum GameAction
{
    Left = 0, Right, Up, Down, Jump, Dash, Melee, Ranged, Interact, Heal
}

/// <summary>
/// 按键绑定：存 PlayerPrefs（key_left 等），和 Volumes 一样跨场景保留。
/// 游戏里读键一律走 KeyBinds.Held / KeyBinds.Down，不再写死 KeyCode。
/// </summary>
public static class KeyBinds
{
    public const int Count = 10;

    public static readonly string[] Labels =
    {
        "向左移动", "向右移动", "攀爬向上", "下蹲 / 下穿", "跳跃",
        "冲刺（闪避）", "近战攻击", "远程攻击", "交互 / 对话", "喝药（药瓶）"
    };

    static readonly string[] Pref =
    {
        "key_left", "key_right", "key_up", "key_down", "key_jump",
        "key_dash", "key_melee", "key_ranged", "key_interact", "key_heal"
    };

    public static readonly KeyCode[] Defaults =
    {
        KeyCode.A, KeyCode.D, KeyCode.W, KeyCode.S, KeyCode.Space,
        KeyCode.LeftShift, KeyCode.J, KeyCode.K, KeyCode.Y, KeyCode.H
    };

    public static KeyCode Get(GameAction a)
    {
        return GetByIndex((int)a);
    }

    public static KeyCode GetByIndex(int i)
    {
        var k = (KeyCode)PlayerPrefs.GetInt(Pref[i], (int)Defaults[i]);
        return k == KeyCode.None ? Defaults[i] : k;
    }

    public static void Set(GameAction a, KeyCode k)
    {
        SetByIndex((int)a, k);
    }

    public static void SetByIndex(int i, KeyCode k)
    {
        PlayerPrefs.SetInt(Pref[i], (int)k);
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        for (int i = 0; i < Count; i++) PlayerPrefs.SetInt(Pref[i], (int)Defaults[i]);
        PlayerPrefs.Save();
    }

    public static bool Held(GameAction a) { return Input.GetKey(Get(a)); }
    public static bool Down(GameAction a) { return Input.GetKeyDown(Get(a)); }
    public static bool Up(GameAction a) { return Input.GetKeyUp(Get(a)); }

    /// <summary>能不能被绑成按键：排除 None、Esc（取消用）、鼠标键和手柄键。</summary>
    public static bool Bindable(KeyCode k)
    {
        if (k == KeyCode.None || k == KeyCode.Escape) return false;
        if (k >= KeyCode.Mouse0) return false;      // 鼠标 + 手柄（Mouse0 之后的枚举都是）
        return true;
    }

    /// <summary>界面上显示的按键名（空格 / 左Shift 等）。</summary>
    public static string Name(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.Space: return "空格";
            case KeyCode.LeftShift: return "左Shift";
            case KeyCode.RightShift: return "右Shift";
            case KeyCode.LeftControl: return "左Ctrl";
            case KeyCode.RightControl: return "右Ctrl";
            case KeyCode.LeftAlt: return "左Alt";
            case KeyCode.RightAlt: return "右Alt";
            case KeyCode.Return: return "回车";
            case KeyCode.KeypadEnter: return "小键盘回车";
            case KeyCode.Escape: return "Esc";
            case KeyCode.Backspace: return "退格";
            case KeyCode.Tab: return "Tab";
            case KeyCode.CapsLock: return "大写锁定";
            case KeyCode.UpArrow: return "↑";
            case KeyCode.DownArrow: return "↓";
            case KeyCode.LeftArrow: return "←";
            case KeyCode.RightArrow: return "→";
            case KeyCode.LeftBracket: return "[";
            case KeyCode.RightBracket: return "]";
            case KeyCode.Backslash: return "\\";
            case KeyCode.Semicolon: return ";";
            case KeyCode.Quote: return "'";
            case KeyCode.Comma: return ",";
            case KeyCode.Period: return ".";
            case KeyCode.Slash: return "/";
            case KeyCode.Minus: return "-";
            case KeyCode.Equals: return "=";
            case KeyCode.BackQuote: return "`";
        }
        if (k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9)
            return ((char)('0' + ((int)k - (int)KeyCode.Alpha0))).ToString();
        return k.ToString();
    }
}
