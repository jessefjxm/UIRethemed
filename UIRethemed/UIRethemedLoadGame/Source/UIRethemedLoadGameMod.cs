using System;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedLoadGame;

/// <summary>
/// The mod: the load / save dialog (and RimSaves' own version of it) inside the theme's window.
/// </summary>
public class UIRethemedLoadGameMod : Mod
{
    public const string HarmonyId = "local.uirethemedloadgame";
    public const string Name = "UI Rethemed - Load Game";

    public static UIRethemedLoadGameSettings Settings;
    public static UIRethemedLoadGameMod Instance;

    public UIRethemedLoadGameMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<UIRethemedLoadGameSettings>();
        Failsafe.Label(LoadGameTab.Part, "UIRethemedLoadGame_TabPart");
        Harmony harmony = new Harmony(HarmonyId);
        try
        {
            harmony.PatchAll(typeof(UIRethemedLoadGameMod).Assembly);
        }
        catch (System.Exception ex)
        {
            Log.Error("[UI Rethemed - Load Game] could not apply its patches: " + ex);
        }
        // The scroll bars are patched by hand: Widgets.BeginScrollView has several overloads, and an
        // attribute patch that resolves ambiguously would stop PatchAll at that class. RimSaves starts
        // both scroll views itself, so the theme intercepts them here to clamp the list and to draw
        // its own 6 px bar instead of the vanilla 16 px strip.
        try
        {
            Harmony scroll = new Harmony(HarmonyId + ".scroll");
            var begin = AccessTools.Method(typeof(Widgets), "BeginScrollView",
                new[] { typeof(Rect), typeof(Vector2).MakeByRefType(), typeof(Rect), typeof(bool) });
            var begin3 = AccessTools.Method(typeof(Widgets), "BeginScrollView",
                new[] { typeof(Rect), typeof(Vector2).MakeByRefType(), typeof(Rect) });
            var end = AccessTools.Method(typeof(Widgets), "EndScrollView", Type.EmptyTypes);
            if (begin != null)
            {
                scroll.Patch(begin,
                    new HarmonyMethod(typeof(LoadGameLayout), nameof(LoadGameLayout.BeginScrollPrefix)));
            }
            if (begin3 != null)
            {
                scroll.Patch(begin3,
                    new HarmonyMethod(typeof(LoadGameLayout), nameof(LoadGameLayout.BeginScrollPrefix3)));
            }
            if (begin == null && begin3 == null)
            {
                Log.Warning("[UI Rethemed - Load Game] Widgets.BeginScrollView not found; vanilla scroll bars remain.");
            }
            if (end != null)
            {
                scroll.Patch(end, prefix: new HarmonyMethod(typeof(LoadGameLayout), nameof(LoadGameLayout.EndScrollPrefix)));
            }
        }
        catch (System.Exception ex)
        {
            Log.Error("[UI Rethemed - Load Game] could not patch scroll bars: " + ex);
        }
        SettingsWindow.UseTheme(this);
    }

    public override string SettingsCategory()
    {
        return "UIRethemedLoadGame_ModName".Translate().ToString();
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        SettingsPage.Draw(inRect);
        SettingsCards.ThemeButton(inRect, SettingsCategory());
        Theme.Reset();
    }
}

public class UIRethemedLoadGameSettings : ModSettings
{
    public bool loadGame = true;

    public System.Collections.Generic.List<string> openSettings =
        new System.Collections.Generic.List<string> { "The dialog" };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref loadGame, "loadGame", true);
        Scribe_Collections.Look(ref openSettings, "openSettings", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            openSettings = openSettings ?? new System.Collections.Generic.List<string> { "The dialog" };
        }
    }
}
