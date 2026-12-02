using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using Verse;
using UnityEngine;

namespace UIRethemedNewColony;

/// <summary>
/// Opens the character creation page straight from the main menu for testing the theme: three
/// generated pawns and a fresh GameInitData, no scenario / world / faction flow. Dev mode only, F10.
///
/// The page itself is the game's own Page_ConfigureStartingPawns, so everything it draws is the real
/// thing - this only skips the five pages in front of it.
/// </summary>
internal static class TestEntry
{
    /// <summary>Called from the F10 hook; builds a throw-away start and pushes the page.</summary>
    public static void Open()
    {
        if (!Prefs.DevMode)
        {
            return;
        }
        if (Find.WindowStack?.WindowOfType<Page_ConfigureStartingPawns>() != null)
        {
            return;
        }
        try
        {
            // The page reads Find.GameInitData, which is Current.Game.InitData: it only exists in a
            // running game. F10 there opens the page over the live init data - the same pawns and the
            // same drawing code the new-colony flow reaches after five pages.
            if (Find.GameInitData == null)
            {
                Log.Warning("[UI Rethemed - New Colony] F10 needs a running game (no GameInitData)");
                return;
            }
            Find.WindowStack.Add(new Page_ConfigureStartingPawns());
            Log.Message("[UI Rethemed - New Colony] test page opened over the live GameInitData");
        }
        catch (Exception ex)
        {
            Log.Error("[UI Rethemed - New Colony] test page failed: " + ex);
        }
    }

    /// <summary>
    /// Watches for the shortcut. Update is overridden in both roots, so the base method alone would
    /// never see a frame: both overrides are hooked.
    /// </summary>
    private static void Watch()
    {
        if (!Prefs.DevMode)
        {
            return;
        }
        try
        {
            // Input, not Event.current: this runs in Update, and reading Event.current outside an
            // OnGUI call throws every frame - which froze the main menu solid when it was tried.
            if (Input.GetKeyDown(KeyCode.F10))
            {
                Open();
            }
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
    }

    [HarmonyPatch(typeof(Root_Entry), nameof(Root_Entry.Update))]
    internal static class Patch_RootEntry_Update
    {
        private static void Prefix()
        {
            Watch();
        }
    }

    [HarmonyPatch(typeof(Root_Play), nameof(Root_Play.Update))]
    internal static class Patch_RootPlay_Update
    {
        private static void Prefix()
        {
            Watch();
        }
    }
}
