using System;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedModsConfig;

/// <summary>On only while the mods config page draws.</summary>
internal static class ModsConfigScope
{
    public static bool On;
}

/// <summary>
/// The mods config page: the theme's window, a title bar, a panel behind each of the page's two
/// columns and one behind the mod's details, with the game's own controls drawn as the theme's.
/// The page keeps its list, its drag and drop, its warnings and its buttons.
/// </summary>
[StaticConstructorOnStartup]
internal static class ModsConfigTab
{
    public const string Part = "Mods config";

    private const float TitleHeight = 40f;

    private static readonly Texture2D TitleIcon = CoreWidgets.Icon("sliders");

    private static float openedAt;

    private static UIRethemedModsConfigSettings Settings => UIRethemedModsConfigMod.Settings;

    public static bool On => Settings != null && Settings.modsConfig && !Failsafe.Failed(Part);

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
        return On && window is Page_ModsConfig;
    }

    public static void Opened()
    {
        openedAt = ThemeMotion.Now;
    }

    /// <summary>The window and its title bar; the page lays out below it.</summary>
    public static float BandTop = -1f;

    public static float BandTopLocal = -1f;

    /// <summary>
    /// The page's own button row sits flush with its bottom edge; the theme pulls it up into the
    /// shared 58 px foot and gives it the same 38 px height as every other page.
    /// </summary>
    public static Rect Level(Rect rect)
    {
        if (BandTopLocal > 0f && rect.y >= BandTopLocal - 8f)
        {
            return new Rect(rect.x, BandTopLocal + (SeriesUi.FooterBand - 38f) / 2f, rect.width, 38f);
        }
        return rect;
    }

    public static void Shell(Rect window, System.Action onClose)
    {
        Failsafe.Watch();
        SeriesUi.Window(window);
        CoreWidgets.TitleBar(new Rect(window.x, window.y, window.width, TitleHeight), TitleIcon,
            "UIRethemedModsConfig_Title".Translate().ToString(), Age, onClose,
            () => Failsafe.Later(() => Find.WindowStack.Add(new Dialog_ModSettings(UIRethemedModsConfigMod.Instance))),
            "UIRethemedCore_OpenSettings".Translate().ToString(), 0f);
    }

    public static void Done()
    {
        ModsConfigScope.On = false;
        Theme.CloseScrolls();
        Theme.Reset();
        Failsafe.Unwatch(Part);
    }
}
