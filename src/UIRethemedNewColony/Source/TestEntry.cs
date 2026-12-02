using System;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using Verse;

namespace UIRethemedNewColony;

/// <summary>
/// Development shortcut for the theme's own screenshots: launching the game with <c>-uitabletest</c>
/// (and a save folder that auto-loads a colony) opens the character-creation page over that colony's
/// own starting pawns, so the three-minute new-colony flow is skipped.
///
/// Gated on the command-line argument, so a normal launch - and every player - never sees it.
/// The page is pushed from Root.Update, not from OnGUI: pushing a window inside the OnGUI pass turned
/// the whole screen black when it was tried.
/// </summary>
internal static class TestEntry
{
    private const string Flag = "uitabletest";

    private static bool opened;
    private static bool logged;

    public static void MaybeOpen()
    {
        if (opened)
        {
            return;
        }
        try
        {
            if (!GenCommandLine.CommandLineArgPassed(Flag))
            {
                return;
            }
            if (!logged)
            {
                logged = true;
                Log.Message("[UI Rethemed - New Colony] test page requested; waiting for a loaded colony");
            }
            if (Current.ProgramState != ProgramState.Playing || Current.Game == null)
            {
                return;
            }
            // A loaded colony: the map is up and GameInitData is the one the save was created with,
            // which is exactly the state the page expects after the new-colony flow.
            if (Find.CurrentMap == null)
            {
                return;
            }
            GameInitData data = Find.GameInitData;
            if (data?.startingAndOptionalPawns == null || data.startingAndOptionalPawns.Count == 0)
            {
                return;
            }
            if (data.startingPawnCount <= 0 || data.startingPawnCount > data.startingAndOptionalPawns.Count)
            {
                data.startingPawnCount = Math.Min(3, data.startingAndOptionalPawns.Count);
            }
            opened = true;
            Find.WindowStack.Add(new Page_ConfigureStartingPawns());
            Log.Message("[UI Rethemed - New Colony] character page opened for the test screenshot");
        }
        catch (Exception ex)
        {
            opened = true;
            Failsafe.Caught(ex);
        }
    }

    /// <summary>Root.Update is virtual; both concrete roots override it, so both are hooked.</summary>
    [HarmonyPatch(typeof(Root_Play), nameof(Root_Play.Update))]
    internal static class Patch_RootPlay_Update
    {
        private static void Prefix()
        {
            MaybeOpen();
        }
    }

    [HarmonyPatch(typeof(Root_Entry), nameof(Root_Entry.Update))]
    internal static class Patch_RootEntry_Update
    {
        private static void Prefix()
        {
            MaybeOpen();
        }
    }
}
