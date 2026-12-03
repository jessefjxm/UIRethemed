using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedLoadGame;

/// <summary>
/// The load / save dialog's frame. It runs before RimSaves' own prefix (which draws the whole dialog
/// itself and returns false), so the theme draws the window and title bar first, hands RimSaves the
/// room below the title bar, and lets it draw every row and button exactly as it always did.
/// </summary>
[HarmonyPatch(typeof(Dialog_FileList), "DoWindowContents")]
internal static class Patch_DialogFileList_DoWindowContents
{
    private static Dialog_FileList footerOn;
    private static Rect footerRect;
    private static bool bandless;
    private static bool shifted;
    private static Action footerClose;

    private static bool rimScrollPatched;

    [HarmonyPriority(900)]
    private static bool Prefix(Dialog_FileList __instance, ref Rect inRect)
    {
        if (!LoadGameTab.Themed(__instance))
        {
            return true;
        }
        if (!rimScrollPatched)
        {
            rimScrollPatched = true;
            try
            {
                var original = AccessTools.Method(typeof(Dialog_FileList), "DoWindowContents");
                var info = original == null ? null : Harmony.GetPatchInfo(original);
                if (info != null)
                {
                    foreach (var p in info.Prefixes)
                    {
                        if (p.owner != "jessefjxm.UIRethemedLoadGame" && p.PatchMethod != null &&
                            p.PatchMethod.DeclaringType != null &&
                            p.PatchMethod.DeclaringType.Namespace != null &&
                            p.PatchMethod.DeclaringType.Namespace.StartsWith("aRandomKiwi"))
                        {
                            new Harmony("jessefjxm.UIRethemedLoadGame.rimscroll.late").Patch(p.PatchMethod,
                                transpiler: new HarmonyMethod(typeof(Patch_Widgets_CheckboxLabeled),
                                    nameof(Patch_Widgets_CheckboxLabeled.RimSavesScrollTranspiler)));
                            Log.Error("[UIRL-STEP] late transpiler=" + p.PatchMethod);
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error("[UIRL-STEP] late transpiler failed: " + ex);
            }
        }
        __instance.doWindowBackground = false;
        __instance.doCloseX = false;
        __instance.doCloseButton = false;
        LoadGameLayout.End();
        try
        {
            Rect window = inRect;
            string title = LoadGameTab.TitleFor(__instance);
            if (Foreign(__instance))
            {
                // RimSaves paints the whole dialog itself from its own corner and ignores the x/y of
                // the rect it is handed, so the theme pushes its drawing into the content area with a
                // group and hands it the room below the title bar and above the foot row.
                LoadGameTab.Shell(window, title, () => __instance.Close());
                GUI.BeginGroup(new Rect(0f, 0f, UI.screenWidth, UI.screenHeight));
                GUI.matrix = Matrix4x4.TRS(new Vector3(8f, 46f, 0f), Quaternion.identity, Vector3.one);
                shifted = true;
                footerOn = __instance;
                // The foot is drawn after RimSaves paints, and `windowRect` is not the rect it was
                // drawn in - anchoring the band and the chip to it put them past the window's edge.
                footerRect = window;
                footerClose = () => __instance.Close();
                // RimSaves lays its own panels out from the bottom of this rect: it puts the list
                // above `height - bottomAreaHeight - 70`, the info panel at a fixed 400 less
                // bottomAreaHeight, and its own bottom row (open folder / status / settings) at
                // `height + 15`. Handing it the full height put that row below the window, which is
                // why the folder button disappeared and only the theme's Cancel chip was left
                // floating over the list. The rect now ends above the foot row and the info panel is
                // shortened by the same amount, so the folder/status/settings row lands inside the
                // window again (the Cancel chip sits over the settings gear, which the title bar's
                // own gear replaces).
                // RimSaves subtracts 45 from this rect before it lays its bottom row out
                // (`inRect.height -= 45f`). The rect handed in therefore carries those 45 px: with
                // 639 here RimSaves' own height is 594, its list/meta end at 636 and its foot row
                // sits at 609 local (655 after the matrix), exactly where LoadGameLayout draws the
                // theme's Cancel and moves the open-folder / settings / count widgets.
                bool saveMode = __instance is Dialog_SaveFileList_Save;
                Rect content = new Rect(0f, 0f, window.width - 16f, window.height - 46f - 60f + 45f);
                // Save mode: the name/save group is inRect.height-45 tall. +8 gives it room for
                // the 613 row (9 under the 604 list, 7 above the 655 footer) without the group
                // clipping; the theme's own content stays 639.
                inRect = saveMode
                    ? new Rect(0f, 0f, content.width, content.height + 8f)
                    : content;
                // Save mode: meta 400 - 20 - 50 = 330 (bottom 606), matching the player's JSON.
                ReserveRimSavesFooter(__instance, saveMode ? 20f : 24f);
                LoadGameLayout.Begin(window, content, saveMode);
                LoadGameLayout.DrawListPanel();
                bandless = true;
            }
            else
            {
                LoadGameTab.Shell(window, title, () => __instance.Close());
                LoadGameTab.Footer(window, null, () => __instance.Close());
                inRect = new Rect(inRect.x, inRect.y + 48f, inRect.width, inRect.height - 48f - 46f);
            }
            LoadGameScope.On = true;
            return true;
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
            LoadGameScope.On = false;
            return true;
        }
    }

    private static bool? rimSaves;

    private static FieldInfo bottomAreaHeight;

    /// <summary>
    /// RimSaves reads this field for the info panel's height and for where the list stops, so the
    /// theme sets it to the room its own foot row needs. Null when RimSaves is not installed.
    /// </summary>
    private static void ReserveRimSavesFooter(Dialog_FileList instance, float reserved)
    {
        bottomAreaHeight ??= AccessTools.Field(typeof(Dialog_FileList), "bottomAreaHeight");
        bottomAreaHeight?.SetValue(instance, reserved);
    }

    /// <summary>
    /// Whether RimSaves draws this dialog. It does not add a subclass for that - it patches
    /// <c>Dialog_FileList.DoWindowContents</c> itself and repaints the whole window, so RimWorld's own
    /// save and load dialogs are just as much "its" as the ones it ships. Detecting it by the
    /// dialog's namespace sent those two down the normal path, where the theme drew a title bar and
    /// RimSaves then painted straight over it.
    /// </summary>
    internal static bool Foreign(Dialog_FileList instance)
    {
        if (rimSaves == null)
        {
            rimSaves = AccessTools.TypeByName("aRandomKiwi.ARS.Dialog_FileList_Patch") != null;
        }
        return rimSaves.Value;
    }

    private static Exception Finalizer(Exception __exception)
    {
        if (shifted)
        {
            shifted = false;
            try
            {
                // After RimSaves, still inside the group/matrix: the scroll bar's black strip
                // otherwise covers the plate's two right rounded corners.
                LoadGameLayout.DrawListBorder();
                LoadGameLayout.DrawInfoBorder();
            }
            catch (Exception ex)
            {
                Failsafe.Caught(ex);
            }
            try
            {
                GUI.matrix = Matrix4x4.identity;
                GUI.EndGroup();
            }
            catch (Exception ex)
            {
                Failsafe.Caught(ex);
            }
        }
        if (footerOn != null)
        {
            try
            {
                LoadGameTab.Footer(footerRect, null, footerClose, bandless);
            }
            catch (Exception ex)
            {
                Failsafe.Caught(ex);
            }
            footerOn = null;
            footerClose = null;
        }
        try
        {
            LoadGameLayout.DrawSaveRow();
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
        LoadGameLayout.End();
        LoadGameTab.Done();
        return __exception;
    }
}

/// <summary>The theme's window fills the whole window rect, so the game's margin is off.</summary>
[HarmonyPatch(typeof(Window), "Margin", MethodType.Getter)]
internal static class Patch_Window_Margin
{
    private static void Postfix(Window __instance, ref float __result)
    {
        // The theme's window surface fills the whole window, so the game's 18 px margin would leave
        // a stripe of the map around it. RimSaves used to be excluded here, which also made the rect
        // it was handed 36 px smaller in both directions - that is the extra inset the old footer
        // arithmetic did not account for.
        if (__instance is Dialog_FileList list && LoadGameTab.Themed(list))
        {
            __result = 0f;
        }
    }
}

[HarmonyPatch(typeof(Window), "PostOpen")]
internal static class Patch_Window_PostOpen
{
    private static void Postfix(Window __instance)
    {
        if (LoadGameTab.Themed(__instance))
        {
            __instance.doWindowBackground = false;
            __instance.drawShadow = false;
            LoadGameTab.Opened();
        }
    }
}

/// <summary>The rows: the game's alternating rows and the theme's green for the picked one.</summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawAltRect))]
internal static class Patch_Widgets_DrawAltRect
{
    private static bool Prefix(Rect rect)
    {
        if (!LoadGameScope.On)
        {
            return true;
        }
        Rounded.Fill(rect, new Color(1f, 1f, 1f, 0.045f));
        return false;
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawLightHighlight))]
internal static class Patch_Widgets_DrawLightHighlight
{
    private static bool Prefix(Rect rect)
    {
        if (!LoadGameScope.On)
        {
            return true;
        }
        // A large highlight is RimSaves' save-preview panel (the small ones are list rows): on the
        // theme's black body a 3.5% white wash reads as nothing, so the panel gets an outline and a
        // slightly stronger fill and the column has a visible edge again.
        if (rect.height >= 80f)
        {
            Rounded.Fill(rect, new Color(1f, 1f, 1f, 0.05f));
            Rounded.Border(rect, new Color(0.55f, 0.58f, 0.6f, 0.55f));
            return false;
        }
        Rounded.Fill(rect, new Color(1f, 1f, 1f, 0.035f));
        return false;
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawHighlightSelected))]
internal static class Patch_Widgets_DrawHighlightSelected
{
    private static bool Prefix(Rect rect)
    {
        if (!LoadGameScope.On)
        {
            return true;
        }
        // The green has to cover the row the background fills, or it reads as a frame inside a
        // frame: same rect, only the border is pulled in by a pixel so it does not bleed.
        Rounded.Fill(rect, Color.Lerp(Theme.BG, Theme.HighlightGreen, 0.30f));
        Rounded.Border(GenUI.ContractedBy(rect, 1f), Theme.HighlightGreen);
        return false;
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawHighlightIfMouseover))]
internal static class Patch_Widgets_DrawHighlightIfMouseover
{
    private static bool Prefix(Rect rect)
    {
        if (!LoadGameScope.On)
        {
            return true;
        }
        if (Mouse.IsOver(rect))
        {
            Rounded.Fill(rect, new Color(1f, 1f, 1f, 0.05f));
        }
        return false;
    }
}

/// <summary>The dialog's own sections and any window background another mod draws inside it.</summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawWindowBackground), new[] { typeof(Rect) })]
internal static class Patch_Widgets_DrawWindowBackground
{
    private static bool Prefix(Rect rect)
    {
        if (!LoadGameScope.On)
        {
            return true;
        }
        Rounded.Fill(rect, Theme.BGLight);
        Rounded.Border(rect, Theme.BGDark);
        return false;
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawMenuSection))]
internal static class Patch_Widgets_DrawMenuSection
{
    private static bool Prefix(Rect rect)
    {
        if (!LoadGameScope.On)
        {
            return true;
        }
        SeriesUi.Panel(rect, 5f);
        return false;
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.ButtonText),
    new[] { typeof(Rect), typeof(string), typeof(bool), typeof(bool), typeof(bool), typeof(TextAnchor?) })]
internal static class Patch_Widgets_ButtonText
{
    private static bool Prefix(Rect rect, string label, bool drawBackground, bool doMouseoverSound, bool active,
        TextAnchor? overrideTextAnchor, ref bool __result)
    {
        if (!LoadGameScope.On || !drawBackground)
        {
            return true;
        }
        __result = SeriesUi.Chip(rect, label, null, active);
        return false;
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.CheckboxLabeled))]
internal static class Patch_Widgets_CheckboxLabeled
{
    private static bool Prefix(Rect rect, string label, ref bool checkOn, bool disabled, Texture2D texChecked,
        Texture2D texUnchecked, bool placeCheckboxNearText, bool paintable)
    {
        if (!LoadGameScope.On)
        {
            return true;
        }
        SeriesUi.TickRow(rect, label, ref checkOn);
        return false;
    }

    /// <summary>
    /// Replaces RimSaves' internal Widgets.BeginScrollView calls with a wrapper that clamps the
    /// list outRect to the themed list bottom before the scroll view is created.
    /// </summary>
    public static IEnumerable<CodeInstruction> RimSavesScrollTranspiler(IEnumerable<CodeInstruction> instructions)
    {
        Log.Error("[UIRL-STEP] transpiler invoked");
        int replaced = 0;
        var target = AccessTools.Method(typeof(Widgets), "BeginScrollView",
            new[] { typeof(Rect), typeof(Vector2).MakeByRefType(), typeof(Rect), typeof(bool) });
        var wrapper = AccessTools.Method(typeof(LoadGameLayout), nameof(LoadGameLayout.BeginScrollViewClamped));
        foreach (var ci in instructions)
        {
            if (ci.opcode == OpCodes.Call && ci.operand is System.Reflection.MethodInfo mi && mi == target)
            {
                replaced++;
                yield return new CodeInstruction(OpCodes.Call, wrapper);
            }
            else
            {
                yield return ci;
            }
        }
        Log.Error("[UIRL-STEP] transpiler replaced=" + replaced);
    }
}
