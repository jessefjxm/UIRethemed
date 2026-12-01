using HarmonyLib;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedMainMenu;

/// <summary>
/// The mod: the entry screen's menu in the theme's buttons, behind a panel of its own.
/// </summary>
public class UIRethemedMainMenuMod : Mod
{
    public const string HarmonyId = "local.uirethemedmainmenu";
    public const string Name = "UI Rethemed - Main Menu";

    public static UIRethemedMainMenuSettings Settings;
    public static UIRethemedMainMenuMod Instance;

    public UIRethemedMainMenuMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<UIRethemedMainMenuSettings>();
        Failsafe.Label(MainMenuTab.Part, "UIRethemedMainMenu_TabPart");
        try
        {
            new Harmony(HarmonyId).PatchAll(typeof(UIRethemedMainMenuMod).Assembly);
        }
        catch (System.Exception ex)
        {
            Log.Error("[UI Rethemed - Main Menu] could not apply its patches: " + ex);
        }
        SettingsWindow.UseTheme(this);
    }

    public override string SettingsCategory()
    {
        return "UIRethemedMainMenu_ModName".Translate().ToString();
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        SettingsPage.Draw(inRect);
        SettingsCards.ThemeButton(inRect, SettingsCategory());
        Theme.Reset();
    }
}

public class UIRethemedMainMenuSettings : ModSettings
{
    public bool mainMenu = true;

    public System.Collections.Generic.List<string> openSettings =
        new System.Collections.Generic.List<string> { "The menu" };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref mainMenu, "mainMenu", true);
        Scribe_Collections.Look(ref openSettings, "openSettings", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            openSettings = openSettings ?? new System.Collections.Generic.List<string> { "The menu" };
        }
    }
}
