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
        Log.Error("[UIRL-LOAD] ctor assembly=" + typeof(UIRethemedLoadGameMod).Assembly.Location + " content=" + content.RootDir);
        Instance = this;
        Settings = GetSettings<UIRethemedLoadGameSettings>();
        Log.Error("[UIRL-STEP] settings ok");
        Failsafe.Label(LoadGameTab.Part, "UIRethemedLoadGame_TabPart");
        Log.Error("[UIRL-STEP] label ok");
        Harmony harmony = new Harmony(HarmonyId);
        try
        {
            harmony.PatchAll(typeof(UIRethemedLoadGameMod).Assembly);
        }
        catch (System.Exception ex)
        {
            Log.Error("[UI Rethemed - Load Game] could not apply its patches: " + ex);
        }
        Log.Error("[UIRL-STEP] patchall done");
        // The scroll bar is patched by hand: Widgets.BeginScrollView has several overloads, and an
        // attribute patch that resolves ambiguously would stop PatchAll at that class.
        try
        {
            Harmony scroll = new Harmony(HarmonyId + ".scroll");
            Log.Error("[UIRL-STEP] scroll block entered");
            var begin = AccessTools.Method(typeof(Widgets), "BeginScrollView",
                new[] { typeof(Rect), typeof(Vector2).MakeByRefType(), typeof(Rect), typeof(bool) });
            var begin3 = AccessTools.Method(typeof(Widgets), "BeginScrollView",
                new[] { typeof(Rect), typeof(Vector2).MakeByRefType(), typeof(Rect) });
            var end = AccessTools.Method(typeof(Widgets), "EndScrollView", Type.EmptyTypes);
            Log.Error("[UIRL-STEP] begin found=" + (begin != null) + " begin3=" + (begin3 != null));
            if (begin != null)
            {
                scroll.Patch(begin,
                    new HarmonyMethod(typeof(LoadGameLayout), nameof(LoadGameLayout.BeginScrollPrefix)));
            }
            Log.Error("[UIRL-STEP] begin4 patched");
            if (begin3 != null)
            {
                scroll.Patch(begin3,
                    new HarmonyMethod(typeof(LoadGameLayout), nameof(LoadGameLayout.BeginScrollPrefix3)));
            }
            if (begin == null && begin3 == null)
            {
                Log.Warning("[UI Rethemed - Load Game] Widgets.BeginScrollView not found; vanilla scroll bars remain.");
            }
            var rimType = AccessTools.TypeByName("aRandomKiwi.ARS.Dialog_FileList_Patch");
            System.Reflection.MethodInfo rimDraw = null;
            if (rimType != null)
            {
                // The RimSaves prefix method is not reliably findable by name (DoWindowContents is a
                // nested compiler class). Ask Harmony for the prefixes on the game method and take
                // the non-theme one; that MethodInfo is exactly what RimSaves draws the list in.
                var original = AccessTools.Method(typeof(Dialog_FileList), "DoWindowContents");
                var info = original == null ? null : Harmony.GetPatchInfo(original);
                if (info != null)
                {
                    foreach (var p in info.Prefixes)
                    {
                        if (p.owner != HarmonyId && p.PatchMethod.DeclaringType != null &&
                            p.PatchMethod.DeclaringType.Assembly == rimType.Assembly)
                        {
                            rimDraw = p.PatchMethod;
                            break;
                        }
                    }
                }
            }
            Log.Error("[UIRL-STEP] begin3 patched; rimType=" + rimType + " rimDraw=" + rimDraw);
            if (rimDraw != null)
            {
                new Harmony(HarmonyId + ".rimscroll").Patch(rimDraw,
                    transpiler: new HarmonyMethod(typeof(Patch_Widgets_CheckboxLabeled),
                        nameof(Patch_Widgets_CheckboxLabeled.RimSavesScrollTranspiler)));
                Log.Error("[UIRL-STEP] transpiler patched");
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
        Log.Error("[UIRL-STEP] ctor end");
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
