using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedNewColony;

/// <summary>On only while one of the new colony's dialogs draws.</summary>
internal static class DialogScope
{
    public static bool On;
}

/// <summary>
/// The dialogs the new colony flow opens: the game's own confirmations, the advanced world settings
/// and the faction list opened from the starting site. The theme draws their window and their foot and
/// gives them a margin; every row, radio and button inside is still the game's.
/// </summary>
internal static class DialogFrame
{
    public const float TitleHeight = 40f;
    public const float Pad = 14f;
    public const float FooterRoom = 56f;

    public static bool Themed(Window window)
    {
        if (!NewColonyTab.On)
        {
            return false;
        }
        return window is Dialog_MessageBox || window is Dialog_AdvancedGameConfig ||
               window is Dialog_FactionDuringLanding;
    }

    /// <summary>Patches a dialog's own drawing, by hand, so one bad type cannot take the rest down.</summary>
    public static void Apply(Harmony harmony)
    {
        MethodInfo margin = AccessTools.PropertyGetter(typeof(Window), "Margin");
        if (margin != null)
        {
            harmony.Patch(margin, null, new HarmonyMethod(typeof(DialogFrame), nameof(MarginPostfix)));
        }

        foreach (string typeName in new[]
                 {
                     "Verse.Dialog_MessageBox", "RimWorld.Dialog_AdvancedGameConfig",
                     "RimWorld.Dialog_FactionDuringLanding"
                 })
        {
            Type type = AccessTools.TypeByName(typeName);
            MethodInfo method = type == null ? null : AccessTools.Method(type, "DoWindowContents");
            if (method == null)
            {
                Log.Warning("[UI Rethemed - New Colony] " + type.Name + " has no DoWindowContents; left as it is.");
                continue;
            }
            try
            {
                // Five positional args: prefix, postfix, transpiler, finalizer. Passing the
                // finalizer in the transpiler slot makes Harmony NRE while reading the IL.
                harmony.Patch(method,
                    new HarmonyMethod(typeof(DialogFrame), nameof(DialogFrame.FramePrefix)),
                    null, null,
                    new HarmonyMethod(typeof(DialogFrame), nameof(DialogFrame.FrameFinalizer)));
                Log.Message("[UI Rethemed - New Colony] themed dialog " + type.Name);
            }
            catch (Exception ex)
            {
                Log.Error("[UI Rethemed - New Colony] could not theme " + type.Name + ": " + ex);
            }
        }
    }

    public static void MarginPostfix(Window __instance, ref float __result)
    {
        if (Themed(__instance))
        {
            __result = 0f;
        }
    }

    public static void PostOpenPostfix(Window __instance)
    {
        if (Themed(__instance))
        {
            __instance.doWindowBackground = false;
            __instance.drawShadow = false;
        }
    }

    public static bool FramePrefix(Window __instance, ref Rect inRect)
    {
        if (!Themed(__instance))
        {
            return true;
        }
        __instance.doWindowBackground = false;
        __instance.doCloseX = false;
        try
        {
            Begin(__instance, ref inRect);
            return true;
        }
        catch (Exception ex)
        {
            Log.Error("[UI Rethemed - New Colony] dialog frame failed: " + ex);
            Failsafe.Caught(ex);
            DialogScope.On = false;
            return true;
        }
    }

    public static Exception FrameFinalizer(Exception __exception)
    {
        DialogScope.On = false;
        Theme.Reset();
        return __exception;
    }

    public static string TitleFor(Window window)
    {
        if (window is Dialog_AdvancedGameConfig)
        {
            return "AdvancedSettings".Translate().ToString();
        }
        if (window is Dialog_FactionDuringLanding)
        {
            return "WorldFactionsTab".Translate().ToString();
        }
        return "UIRethemedNewColony_Confirm".Translate().ToString();
    }

    /// <summary>
    /// The window's surface and its foot. These dialogs lay their content out from the window's own
    /// corner (Listing_Standard / absolute rects), so the theme cannot move their content down; the
    /// title bar would be painted over, and it is left for the dialog's own title line.
    /// </summary>
    public static void Begin(Window window, ref Rect rect)
    {
        Failsafe.Watch();
        SeriesUi.Window(rect);
        SeriesUi.FooterBar(rect, FooterRoom);
        // The content of these dialogs is laid out from the window's own corner (Listing_Standard on
        // inRect.AtZero()); a GUI group offset around it breaks their scroll views and matrices, so
        // the frame stays flush and only the surface, the foot and the controls are the theme's.
        DialogScope.On = true;
    }

    public static void Done()
    {
        DialogScope.On = false;
        Theme.Reset();
    }
}
