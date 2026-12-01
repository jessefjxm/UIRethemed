using HarmonyLib;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedModsConfig;

/// <summary>
/// The mod: the mods config page (the two lists, the details, the buttons) in the theme.
/// </summary>
public class UIRethemedModsConfigMod : Mod
{
    public const string HarmonyId = "local.uirethemedmodsconfig";
    public const string Name = "UI Rethemed - Mod Config";

    public static UIRethemedModsConfigSettings Settings;
    public static UIRethemedModsConfigMod Instance;

    public UIRethemedModsConfigMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<UIRethemedModsConfigSettings>();
        Failsafe.Label(ModsConfigTab.Part, "UIRethemedModsConfig_TabPart");
        Harmony harmony = new Harmony(HarmonyId);
        try
        {
            harmony.PatchAll(typeof(UIRethemedModsConfigMod).Assembly);
        }
        catch (System.Exception ex)
        {
            Log.Error("[UI Rethemed - Mod Config] could not apply its patches: " + ex);
        }
        SettingsWindow.UseTheme(this);
    }

    public override string SettingsCategory()
    {
        return "UIRethemedModsConfig_ModName".Translate().ToString();
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        SettingsPage.Draw(inRect);
        SettingsCards.ThemeButton(inRect, SettingsCategory());
        Theme.Reset();
    }
}

public class UIRethemedModsConfigSettings : ModSettings
{
    public bool modsConfig = true;

    public System.Collections.Generic.List<string> openSettings =
        new System.Collections.Generic.List<string> { "The page" };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref modsConfig, "modsConfig", true);
        Scribe_Collections.Look(ref openSettings, "openSettings", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            openSettings = openSettings ?? new System.Collections.Generic.List<string> { "The page" };
        }
    }
}
