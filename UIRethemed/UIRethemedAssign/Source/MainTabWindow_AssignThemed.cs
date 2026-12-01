using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedAssign;

/// <summary>
/// The Assign tab itself. The game's own button is pointed here by the mod's XML patch, so the tab
/// is this window rather than the game's: nothing is patched onto the shared pawn-table window, and
/// the Work and Schedule tabs see no other mod on theirs.
///
/// With the theme off (or after a problem with drawing it) the window is the game's own tab again:
/// its margin, its size and its table, exactly as before.
/// </summary>
public class MainTabWindow_AssignThemed : MainTabWindow_PawnTable
{
    protected override PawnTableDef PawnTableDef => PawnTableDefOf.Assign;

    protected override IEnumerable<Pawn> Pawns =>
        PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists
            .Where(pawn => !pawn.DevelopmentalStage.Baby());

    protected override float Margin => AssignTab.On ? 0f : base.Margin;

    public override Vector2 RequestedTabSize => AssignTab.On ? AssignTab.SizeFor(this) : base.RequestedTabSize;

    public override void PostOpen()
    {
        base.PostOpen();
        bool themed = AssignTab.Themed(this);
        doWindowBackground = !themed;
        if (themed)
        {
            AssignTab.Opened();
        }
    }

    public override void DoWindowContents(Rect rect)
    {
        bool themed = AssignTab.Themed(this);
        doWindowBackground = !themed;
        if (!themed)
        {
            base.DoWindowContents(rect);
            return;
        }
        if (AssignTab.Draw(this, rect))
        {
            return;
        }
        doWindowBackground = true;
        Notify_ResolutionChanged();
        if (Event.current.type != EventType.Used && Event.current.type != EventType.Repaint)
        {
            Event.current.Use();
        }
    }
}
