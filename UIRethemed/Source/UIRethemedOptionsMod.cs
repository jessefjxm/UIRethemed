using HarmonyLib;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedOptions;

/// <summary>
/// The mod: the theme's own options window, and the settings that turn it off again.
/// </summary>
public class UIRethemedOptionsMod : Mod
{
    public const string HarmonyId = "local.uirethemedoptions";
    public const string Name = "UI Rethemed - Options";

    public static UIRethemedOptionsSettings Settings;
    public static UIRethemedOptionsMod Instance;

    public UIRethemedOptionsMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<UIRethemedOptionsSettings>();
        Failsafe.Label(OptionsTab.Part, "UIRethemedOptions_TabPart");
        new Harmony(HarmonyId).PatchAll(typeof(UIRethemedOptionsMod).Assembly);
        SettingsWindow.UseTheme(this);
    }

    public override string SettingsCategory()
    {
        return "UIRethemedOptions_ModName".Translate().ToString();
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        SettingsPage.Draw(inRect);
        SettingsCards.ThemeButton(inRect, SettingsCategory());
        Theme.Reset();
    }
}

/// <summary>
/// Whether the window is themed, how wide it opens, and whether the options rows keep the game's
/// order (they always do; the setting is for the window's own size).
/// </summary>
public class UIRethemedOptionsSettings : ModSettings
{
    public bool optionsWindow = true;
    public bool showDev = false;
    public float width = 1040f;
    public float height = 740f;

    public System.Collections.Generic.List<string> openSettings =
        new System.Collections.Generic.List<string> { "The window" };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref optionsWindow, "optionsWindow", true);
        Scribe_Values.Look(ref showDev, "showDev", false);
        Scribe_Values.Look(ref width, "width", 1040f);
        Scribe_Values.Look(ref height, "height", 740f);
        Scribe_Collections.Look(ref openSettings, "openSettings", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            openSettings = openSettings ?? new System.Collections.Generic.List<string> { "The window" };
            width = Mathf.Clamp(width, 760f, 1600f);
            height = Mathf.Clamp(height, 520f, 1100f);
        }
    }
}
