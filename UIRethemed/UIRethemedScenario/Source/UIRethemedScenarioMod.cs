using HarmonyLib;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedScenario;

/// <summary>
/// The mod: the theme's own scenario editor, and the setting that puts the game's back.
/// </summary>
public class UIRethemedScenarioMod : Mod
{
    public const string HarmonyId = "local.uirethemedscenario";
    public const string Name = "UI Rethemed - Scenario Editor";

    public static UIRethemedScenarioSettings Settings;
    public static UIRethemedScenarioMod Instance;

    public UIRethemedScenarioMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<UIRethemedScenarioSettings>();
        Failsafe.Label(ScenarioTab.Part, "UIRethemedScenario_TabPart");
        try
        {
            new Harmony(HarmonyId).PatchAll(typeof(UIRethemedScenarioMod).Assembly);
        }
        catch (System.Exception ex)
        {
            Log.Error("[UI Rethemed - Scenario Editor] could not apply its patches: " + ex);
        }
        SettingsWindow.UseTheme(this);
    }

    public override string SettingsCategory()
    {
        return "UIRethemedScenario_ModName".Translate().ToString();
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        SettingsPage.Draw(inRect);
        SettingsCards.ThemeButton(inRect, SettingsCategory());
        Theme.Reset();
    }
}

public class UIRethemedScenarioSettings : ModSettings
{
    public bool scenarioEditor = true;

    public System.Collections.Generic.List<string> openSettings =
        new System.Collections.Generic.List<string> { "The page" };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref scenarioEditor, "scenarioEditor", true);
        Scribe_Collections.Look(ref openSettings, "openSettings", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            openSettings = openSettings ?? new System.Collections.Generic.List<string> { "The page" };
        }
    }
}
