using System;
using System.Collections.Generic;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedAssign;

/// <summary>
/// The mod's settings, as the series draws settings: folding cards, the same in every mod.
/// </summary>
[StaticConstructorOnStartup]
internal static class SettingsPage
{
    private static readonly SettingsCards Cards =
        new SettingsCards("UIRethemedAssign", () => UIRethemedAssignMod.Settings.openSettings);

    private static readonly Texture2D WindowTex = CoreWidgets.Icon("frame-corners");
    private static readonly Texture2D BulkTex = CoreWidgets.Icon("users-three");

    private static Vector2 scroll;
    private static float contentHeight = 420f;

    private static UIRethemedAssignSettings Settings => UIRethemedAssignMod.Settings;

    public static void Draw(Rect rect)
    {
        try
        {
            contentHeight = Cards.Column(rect, ref scroll, contentHeight, AllCards);
        }
        finally
        {
            Theme.CloseScrolls();
            Theme.Reset();
        }
        Cards.Finish();
    }

    private static float AllCards(float y, float width)
    {
        y = Cards.Card(y, width, "The tab", AssignWidgets.Title,
            "UIRethemedAssign_Settings_Tab".Translate().ToString(), TabSummary(), TabCard);
        if (Settings.assignTab)
        {
            y = Cards.Card(y, width, "Bulk", BulkTex,
                "UIRethemedAssign_Settings_Bulk".Translate().ToString(), BulkSummary(), BulkCard);
            y = Cards.Card(y, width, "Window", WindowTex,
                "UIRethemedAssign_Settings_Window".Translate().ToString(), Settings.size.Summary, WindowCard);
        }
        return y;
    }

    private static string TabSummary()
    {
        return Settings.assignTab
            ? "UIRethemedAssign_Settings_On".Translate().ToString()
            : "UIRethemedAssign_Settings_Off".Translate().ToString();
    }

    private static string BulkSummary()
    {
        if (!Settings.bulkEdit)
        {
            return "UIRethemedAssign_Settings_Off".Translate().ToString();
        }
        return Settings.manageButtons
            ? "UIRethemedAssign_Settings_BulkOn".Translate().ToString()
            : "UIRethemedAssign_Settings_BulkQuiet".Translate().ToString();
    }

    private static void TabCard(Listing_Standard listing)
    {
        bool themed = Settings.assignTab;
        if (SettingsCards.Tick(listing, "UIRethemedAssign_Settings_Theme".Translate().ToString(), ref themed, "UIRethemedAssign_Settings_ThemeTip".Translate().ToString()))
        {
            Settings.assignTab = themed;
        }
        SettingsCards.Hint(listing, "UIRethemedAssign_Settings_ThemeHint".Translate().ToString());
    }

    private static void BulkCard(Listing_Standard listing)
    {
        bool bulk = Settings.bulkEdit;
        if (SettingsCards.Tick(listing, "UIRethemedAssign_Settings_BulkTick".Translate().ToString(), ref bulk, "UIRethemedAssign_Settings_BulkTickTip".Translate().ToString()))
        {
            Settings.bulkEdit = bulk;
        }
        bool manage = Settings.manageButtons;
        if (SettingsCards.Tick(listing, "UIRethemedAssign_Settings_ManageTick".Translate().ToString(), ref manage, "UIRethemedAssign_Settings_ManageTickTip".Translate().ToString()))
        {
            Settings.manageButtons = manage;
        }
        bool mark = Settings.markHovered;
        if (SettingsCards.Tick(listing, "UIRethemedAssign_Settings_MarkTick".Translate().ToString(), ref mark, "UIRethemedAssign_Settings_MarkTickTip".Translate().ToString()))
        {
            Settings.markHovered = mark;
        }
    }

    private static void WindowCard(Listing_Standard listing)
    {
        bool fit = Settings.fitToColonists;
        if (SettingsCards.Tick(listing, "UIRethemedAssign_Settings_Fit".Translate().ToString(), ref fit, "UIRethemedAssign_Settings_FitTip".Translate().ToString()))
        {
            Settings.fitToColonists = fit;
        }
        Settings.size.DoSettings(listing, "UIRethemedAssign_Settings_TabSize".Translate().ToString(), Cards);
    }
}
