using HarmonyLib;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedNewColony;

/// <summary>
/// The mod: the new colony's pages (scenario, storyteller, world, colonists) in the theme.
/// </summary>
public class UIRethemedNewColonyMod : Mod
{
    public const string HarmonyId = "local.uirethemednewcolony";
    public const string Name = "UI Rethemed - New Colony";

    public static UIRethemedNewColonySettings Settings;
    public static UIRethemedNewColonyMod Instance;

    public UIRethemedNewColonyMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<UIRethemedNewColonySettings>();
        Failsafe.Label(NewColonyTab.Part, "UIRethemedNewColony_TabPart");
        Harmony harmony = new Harmony(HarmonyId);
        try
        {
            harmony.PatchAll(typeof(UIRethemedNewColonyMod).Assembly);
        }
        catch (System.Exception ex)
        {
            Log.Error("[UI Rethemed - New Colony] could not apply its patches: " + ex);
        }
        try
        {
            CharacterEditorBridge.Apply(harmony);
            DialogFrame.Apply(harmony);
        }
        catch (System.Exception ex)
        {
            Log.Error("[UI Rethemed - New Colony] could not patch the dialogs: " + ex);
        }
        try
        {
            NewColonyTab.PatchPages(harmony);
        }
        catch (System.Exception ex)
        {
            Log.Error("[UI Rethemed - New Colony] could not patch the pages: " + ex);
        }
        SettingsWindow.UseTheme(this);
    }

    public override string SettingsCategory()
    {
        return "UIRethemedNewColony_ModName".Translate().ToString();
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        SettingsPage.Draw(inRect);
        SettingsCards.ThemeButton(inRect, SettingsCategory());
        Theme.Reset();
    }
}

public class UIRethemedNewColonySettings : ModSettings
{
    public bool newColony = true;

    public System.Collections.Generic.List<string> openSettings =
        new System.Collections.Generic.List<string> { "The pages" };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref newColony, "newColony", true);
        Scribe_Collections.Look(ref openSettings, "openSettings", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            openSettings = openSettings ?? new System.Collections.Generic.List<string> { "The pages" };
        }
    }
}
