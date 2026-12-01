using HarmonyLib;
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
