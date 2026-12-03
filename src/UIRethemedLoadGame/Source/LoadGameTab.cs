using System;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedLoadGame;

/// <summary>On only while a load / save dialog draws.</summary>
internal static class LoadGameScope
{
    public static bool On;
}

/// <summary>
/// The load / save dialog: the theme's window and title bar around it, the game's own list, rows and
/// buttons inside. RimSaves replaces this dialog's contents with its own (folders, previews, lite mode
/// and all), so the theme only frames it and repaints the controls it can see — it never takes the
/// drawing away from RimSaves.
/// </summary>
[StaticConstructorOnStartup]
internal static class LoadGameTab
{
    public const string Part = "Load game";

    private const float TitleHeight = 40f;
    private const float FooterHeight = 38f;

    private static readonly Texture2D TitleIcon = CoreWidgets.Icon("folder");

    private static float openedAt;

    private static UIRethemedLoadGameSettings Settings => UIRethemedLoadGameMod.Settings;

    public static bool On => Settings != null && Settings.loadGame && !Failsafe.Failed(Part);

    private static float Age
    {
        get
        {
            if (!ThemeMotion.On)
            {
                return float.MaxValue;
            }
            return ThemeMotion.Now - openedAt;
        }
    }

    public static bool Themed(Window window)
    {
        return On && window is Dialog_FileList;
    }

    public static void Opened()
    {
        openedAt = ThemeMotion.Now;
    }

    public static string TitleFor(Window window)
    {
        string name = window.GetType().Name;
        bool save = name.IndexOf("Save", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    name.IndexOf("Load", StringComparison.OrdinalIgnoreCase) < 0;
        // "SaveGame" has no translation in 1.7 and came out as the raw key in the title bar.
        return (save ? "Save".Translate() : "LoadGame".Translate()).ToString();
    }

    /// <summary>The window and its title bar, at the whole window rect.</summary>
    public static void Shell(Rect window, string title, Action onClose)
    {
        Failsafe.Watch();
        SeriesUi.Window(window);
        CoreWidgets.TitleBar(new Rect(window.x, window.y, window.width, TitleHeight), TitleIcon, title, Age, onClose,
            () => Failsafe.Later(() => Find.WindowStack.Add(new Dialog_ModSettings(UIRethemedLoadGameMod.Instance))),
            "UIRethemedCore_OpenSettings".Translate().ToString(), 0f);
    }

    /// <summary>
    /// The frame for a dialog another mod draws itself (RimSaves): the theme's window surface only,
    /// without a title bar, because that dialog paints its own top edge and cannot be pushed down
    /// without losing its search box.
    /// </summary>
    public static void Frame(Rect window)
    {
        Failsafe.Watch();
        SeriesUi.Window(window);
    }

    /// <summary>The dialog's foot: its name at the left, one chip at the right that closes it.</summary>
    public static void Footer(Rect window, string title, Action onClose, bool bandless = false)
    {
        const float fh = 38f;
        if (!bandless)
        {
            SeriesUi.FooterBar(window, SeriesUi.FooterBand);
        }
        // RimSaves draws its own foot row 15 px below the content rect, i.e. 45 px above the
        // window's bottom edge: the theme's chip shares that line instead of floating inside the
        // list, which is what "取消按钮飞上去了" was.
        float y = bandless
            ? (LoadGameLayout.Active
                ? LoadGameLayout.FootY + (LoadGameLayout.FootRowHeight - fh) / 2f
                : window.yMax - 45f)
            : window.yMax - SeriesUi.FooterBand + (SeriesUi.FooterBand - fh) / 2f;
        Rect footer = new Rect(window.x + SeriesUi.Pad, y, window.width - SeriesUi.Pad * 2f, fh);
        // The chip's own label goes through Widgets.Label; the RimSaves foot-label patch must not
        // move it (it did once, leaving "取消" floating one row above its button).
        LoadGameLayout.ThemeDrawing = true;
        try
        {
            if (!title.NullOrEmpty())
            {
                Theme.LabelTruncated(new Rect(footer.x + 2f, footer.y, footer.width - 170f, footer.height), title,
                    TextAnchor.MiddleLeft, Theme.TextBright);
            }
            // Escape is the window's own business (closeOnCancel); only the chip closes from here.
            if (SeriesUi.Chip(new Rect(footer.xMax - 150f, footer.y, 150f, footer.height), "Cancel".Translate().ToString()))
            {
                onClose?.Invoke();
            }
        }
        finally
        {
            LoadGameLayout.ThemeDrawing = false;
        }
    }

    public static void Done()
    {
        LoadGameScope.On = false;
        Theme.CloseScrolls();
        Theme.Reset();
        Failsafe.Unwatch(Part);
    }
}
