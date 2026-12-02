using System;
using System.Reflection;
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
            // One patch class that cannot bind (an ambiguous method name is enough) used to take the
            // rest of the list down with it: PatchAll stops at the first throwing class. Applying the
            // classes one by one means a bad one costs only itself.
            foreach (Type type in typeof(UIRethemedNewColonyMod).Assembly.GetTypes())
            {
                // Some classes carry more than one [HarmonyPatch] attribute (a target and a method,
                // for instance), so this must count them rather than ask for a single one.
                if (type.GetCustomAttributes(typeof(HarmonyPatch), true).Length == 0)
                {
                    continue;
                }
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception ex)
                {
                    Log.Error("[UI Rethemed - New Colony] patch class " + type.Name + " failed: " + ex);
                }
            }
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
