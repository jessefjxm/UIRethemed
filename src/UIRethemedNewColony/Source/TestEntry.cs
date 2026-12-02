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
            if (data == null)
            {
                // A loaded save does not carry InitData - it only exists while a new game is being
                // built. The page reads Find.GameInitData, so give the running game a throw-away one
                // filled from the colony (nothing else reads it after the load).
                data = new GameInitData();
                Current.Game.InitData = data;
                Log.Message("[UI Rethemed - New Colony] test GameInitData created for the loaded colony");
            }
            // A loaded save carries no starting pawns, or only the ones it kept: the page's list is
            // exactly what the player would see, so fill it with the colony's own free colonists.
            if (data.startingAndOptionalPawns == null)
            {
                data.startingAndOptionalPawns = new System.Collections.Generic.List<Pawn>();
            }
            if (data.startingAndOptionalPawns.Count == 0)
            {
                foreach (Pawn pawn in Find.CurrentMap.mapPawns.FreeColonists)
                {
                    data.startingAndOptionalPawns.Add(pawn);
                }
            }
            if (data.startingAndOptionalPawns.Count == 0)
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
