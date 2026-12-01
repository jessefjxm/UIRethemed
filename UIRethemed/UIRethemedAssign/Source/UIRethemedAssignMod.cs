using HarmonyLib;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedAssign;

/// <summary>
/// The mod: one Harmony id, the settings, and the line in the log that says it started.
/// Everything it draws is Core's, so it follows the player's palette, pattern and animations.
/// </summary>
public class UIRethemedAssignMod : Mod
{
    public const string HarmonyId = "local.uirethemedassign";
    public const string Name = "UI Rethemed - Assign";

    public static UIRethemedAssignSettings Settings;
    public static UIRethemedAssignMod Instance;

    public UIRethemedAssignMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<UIRethemedAssignSettings>();
        Failsafe.Label(AssignTab.Part, "UIRethemedAssign_TabPart");
        new Harmony(HarmonyId).PatchAll(typeof(UIRethemedAssignMod).Assembly);
        LongEventHandler.ExecuteWhenFinished(AssignTab.WarnAboutOtherMods);
        SettingsWindow.UseTheme(this);
        StartupLog.WhenLoaded(Name, content.ModMetaData.ModVersion, true, typeof(UIRethemedAssignMod).Assembly);
    }

    public override string SettingsCategory()
    {
        return "UIRethemedAssign_ModName".Translate().ToString();
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        SettingsPage.Draw(inRect);
        SettingsCards.ThemeButton(inRect, SettingsCategory());
        Theme.Reset();
    }
}

/// <summary>
/// What players can change about the tab. Like the rest of the series it keeps it short: whether the
/// tab is themed at all, whether the bottom bar may change many colonists at once, whether the
/// window shrinks to the colony, and the size the tab opens at.
/// </summary>
public class UIRethemedAssignSettings : ModSettings
{
    public bool assignTab = true;
    public bool bulkEdit = true;
    public bool manageButtons = true;
    public bool fitToColonists = true;
    public bool markHovered = true;

    public readonly TabSize size = new TabSize(new FloatRange(0.7f, 1.6f), new FloatRange(0.6f, 1.3f), true, true);

    public System.Collections.Generic.List<string> openSettings =
        new System.Collections.Generic.List<string> { "The tab" };

    public override void ExposeData()
    {
        Scribe_Values.Look(ref assignTab, "assignTab", true);
        Scribe_Values.Look(ref bulkEdit, "bulkEdit", true);
        Scribe_Values.Look(ref manageButtons, "manageButtons", true);
        Scribe_Values.Look(ref fitToColonists, "fitToColonists", true);
        Scribe_Values.Look(ref markHovered, "markHovered", true);
        size.Look();
        Scribe_Collections.Look(ref openSettings, "openSettings", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            openSettings = openSettings ?? new System.Collections.Generic.List<string> { "The tab" };
        }
    }
}
