using System.Collections.Generic;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedMainMenu;

/// <summary>
/// On only while the entry screen's menu draws.
/// </summary>
internal static class MainMenuScope
{
    public static bool On;
}

/// <summary>
/// The entry screen's menu, drawn the way the series draws its own menu: a panel for each column,
/// the game's options as equal chips with room between them, the links as rows with their pictures.
/// The game still owns the list; this only draws it.
/// </summary>
[StaticConstructorOnStartup]
internal static class MainMenuTab
{
    public const string Part = "Main menu";

    private const float Pad = 8f;
    public const float ButtonHeight = 40f;
    public const float LinkHeight = 26f;
    private const float LanguageRoom = 60f;

    private static readonly Texture2D MenuIcon = CoreWidgets.Icon("list");

    private static UIRethemedMainMenuSettings Settings => UIRethemedMainMenuMod.Settings;

    public static bool On => Settings != null && Settings.mainMenu && !Failsafe.Failed(Part);

    public static void Enter()
    {
        MainMenuScope.On = true;
    }

    public static void Leave()
    {
        MainMenuScope.On = false;
        Theme.Reset();
    }

    public static Texture2D Icon()
    {
        return MenuIcon;
    }

    /// <summary>
    /// The panel behind one column. It starts exactly at the column's own corner: the menu is drawn
    /// inside a group, so anything reaching past its left or top edge is clipped away — which is what
    /// used to cut the panel's left and top borders off.
    /// </summary>
    public static void DrawPanel(Rect rect, List<ListableOption> options)
    {
        bool links = IsLinks(options);
        float spacing = 7f;
        float total = 0f;
        for (int i = 0; i < options.Count; i++)
        {
            total += RowHeight(rect.width, options[i].label, links) + spacing;
        }

        float extra = links ? LanguageRoom : 0f;
        SeriesUi.Panel(new Rect(rect.x, rect.y, rect.width, total + extra + Pad * 2f), 0f);
    }

    private static float RowHeight(float width, string label, bool link)
    {
        if (!link)
        {
            return ButtonHeight;
        }
        return Mathf.Max(LinkHeight, Text.CalcHeight(label, width - Pad * 2f - 32f));
    }

    /// <summary>
    /// One row: a chip for an option, or a picture and words for a link. A link is as tall as its
    /// words need at this width — the game does the same, and the fixed 26 px used to turn a long
    /// Chinese link into "…".
    /// </summary>
    public static float DrawRow(Vector2 pos, float width, string label, Texture image, bool link, out Rect rect)
    {
        float inner = width - Pad * 2f;
        float height = RowHeight(width, label, link);
        rect = new Rect(pos.x + Pad, pos.y + Pad, inner, height);
        if (link)
        {
            Link(rect, label, image);
        }
        else
        {
            SeriesUi.ChipLeft(rect, label, OptionIcon(label), false, true, null, false);
        }
        return height;
    }


    /// <summary>
    /// The picture for one of the menu's own options, the way the author's menu gives each entry an
    /// icon. Matched on the game's translation key, so it works in any language.
    /// </summary>
    public static Texture OptionIcon(string label)
    {
        if (label.NullOrEmpty())
        {
            return null;
        }
        foreach (string key in new[]
                 {
                     "Tutorial", "NewColony", "Save", "LoadGame", "ReviewScenario", "Options", "Mods", "Credits",
                     "DevQuickTest", "QuitToMainMenu", "QuitToOS", "SaveAndQuitToMainMenu", "SaveAndQuitToOS"
                 })
        {
            if (label == key.Translate().ToString())
            {
                return CoreWidgets.Icon(IconFor(key));
            }
        }
        return null;
    }

    private static string IconFor(string key)
    {
        switch (key)
        {
            case "Tutorial":
                return "clipboard-text";
            case "NewColony":
                return "globe";
            case "Save":
            case "SaveAndQuitToMainMenu":
            case "SaveAndQuitToOS":
                return "floppy-disk";
            case "ReviewScenario":
                return "scroll";
            case "DevQuickTest":
                return "lightning";
            case "LoadGame":
                return "folder";
            case "Options":
                return "sliders";
            case "Mods":
                return "puzzle-piece";
            case "Credits":
                return "users";
            case "QuitToMainMenu":
                return "arrow-left";
            default:
                return "x";
        }
    }

    /// <summary>
    /// The right column's links keep the game's own pictures, but the theme draws the ones it knows
    /// with its own glyphs so both columns speak the same icon language.
    /// </summary>
    private static Texture LinkIcon(string label)
    {
        if (label.NullOrEmpty())
        {
            return null;
        }
        if (label.Contains("Reddit") || label.Contains("红迪"))
        {
            return CoreWidgets.Icon("chats-circle");
        }
        if (label.Contains("Wiki") || label.Contains("维基"))
        {
            return CoreWidgets.Icon("book-open");
        }
        if (label.Contains("Translate") || label.Contains("翻译"))
        {
            return CoreWidgets.Icon("chat-text");
        }
        if (label.Contains("Soundtrack") || label.Contains("原声"))
        {
            return CoreWidgets.Icon("music-notes");
        }
        if (label.Contains("Twitter") || label.Contains("X") || label.Contains("博客"))
        {
            return CoreWidgets.Icon("x");
        }
        if (label.Contains("Design") || label.Contains("设计"))
        {
            return CoreWidgets.Icon("pencil");
        }
        if (label.Contains("Ludeon") || label.Contains("介绍"))
        {
            return CoreWidgets.Icon("globe");
        }
        return null;
    }

    private static void Link(Rect row, string label, Texture image)
    {
        bool over = Mouse.IsOver(row);
        if (over)
        {
            Rounded.Fill(row, new Color(1f, 1f, 1f, 0.06f));
        }
        float x = row.x + 4f;
        Texture glyph = LinkIcon(label) ?? image;
        if (glyph != null)
        {
            GUI.color = over ? Color.white : Theme.TextDim;
            GUI.DrawTexture(new Rect(x, Mathf.Round(row.center.y - 10f), 20f, 20f), glyph);
            GUI.color = Color.white;
            x += 28f;
        }
        Color old = GUI.color;
        GUI.color = over ? Color.white : Theme.TextBright;
        Widgets.Label(new Rect(x, row.y, row.xMax - x - 4f, row.height), label);
        GUI.color = old;
    }

    /// <summary>
    /// The language's own name, without the game's "English words (native name)" wrapper: the button
    /// under the links is only as wide as the column, and what it should say is what you picked.
    /// </summary>
    public static string NativeShortName(string friendlyName)
    {
        if (friendlyName.NullOrEmpty())
        {
            return friendlyName;
        }
        int open = friendlyName.LastIndexOf('(');
        int close = friendlyName.LastIndexOf(')');
        if (open >= 0 && close > open + 1)
        {
            return friendlyName.Substring(open + 1, close - open - 1).Trim();
        }
        return friendlyName;
    }

    private static bool IsLinks(List<ListableOption> options)
    {
        for (int i = 0; i < options.Count; i++)
        {
            if (options[i] is ListableOption_WebLink)
            {
                return true;
            }
        }
        return false;
    }
}
