using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Fits story and dialogue text to the party actually playing (1-4 heroes).
//   {heroes}  the party's names: "Bean", "Bean and Mochi", "Bean, Mochi and Pip"
//   {count}   how many: "one" ... "four" ({Count} capitalized)
//   {solo text|party text}  the first part when playing alone, the second with two or more
// Names and counts are filled in first, so they can sit inside a {solo|party} choice.
public static class StoryText
{
    // The heroes in play, this device's own first.
    public static List<string> PartyNames()
    {
        List<string> names = new List<string>();
        GameManager gm = GameManager.Instance;

        if (Net.Active)
        {
            PlayerAvatar local = PlayerRegistry.Local;
            foreach (PlayerAvatar avatar in PlayerRegistry.All)
            {
                NetPlayer player = avatar != null ? avatar.GetComponent<NetPlayer>() : null;
                if (player == null)
                {
                    continue;
                }
                string name = PlayerCharacters.Get(player.CharacterId).name;
                if (avatar == local)
                {
                    names.Insert(0, name);
                }
                else
                {
                    names.Add(name);
                }
            }
        }

        if (names.Count == 0)
        {
            names.Add(PlayerCharacters.Get(gm != null ? gm.playerCharacter : PlayerCharacters.DefaultId).name);
        }
        return names;
    }

    public static string Format(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0)
        {
            return text;
        }

        List<string> names = PartyNames();
        string count = CountWord(names.Count);
        text = text
            .Replace("{heroes}", Join(names))
            .Replace("{count}", count)
            .Replace("{Count}", char.ToUpper(count[0]) + count.Substring(1));

        bool solo = names.Count <= 1;
        StringBuilder result = new StringBuilder(text.Length);
        int i = 0;
        while (i < text.Length)
        {
            int open = text.IndexOf('{', i);
            int close = open >= 0 ? text.IndexOf('}', open) : -1;
            if (open < 0 || close < 0)
            {
                result.Append(text, i, text.Length - i);
                break;
            }

            result.Append(text, i, open - i);
            string inner = text.Substring(open + 1, close - open - 1);
            int bar = inner.IndexOf('|');
            if (bar >= 0)
            {
                result.Append(solo ? inner.Substring(0, bar) : inner.Substring(bar + 1));
            }
            else
            {
                result.Append(text, open, close - open + 1); // not ours: leave it as written
            }
            i = close + 1;
        }
        return result.ToString();
    }

    public static string[] Format(string[] lines)
    {
        if (lines == null)
        {
            return null;
        }
        string[] formatted = new string[lines.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            formatted[i] = Format(lines[i]);
        }
        return formatted;
    }

    static string Join(List<string> names)
    {
        if (names.Count == 1)
        {
            return names[0];
        }
        return string.Join(", ", names.GetRange(0, names.Count - 1).ToArray()) + " and " + names[names.Count - 1];
    }

    static string CountWord(int n)
    {
        switch (n)
        {
            case 1: return "one";
            case 2: return "two";
            case 3: return "three";
            case 4: return "four";
            default: return n.ToString();
        }
    }
}
