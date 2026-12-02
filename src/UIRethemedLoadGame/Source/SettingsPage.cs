using System.Collections.Generic;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedLoadGame;

/// <summary>
/// This mod's own settings, as folding cards like the rest of the series.
/// </summary>
[StaticConstructorOnStartup]
internal static class SettingsPage
{
    private static readonly SettingsCards Cards =
        new SettingsCards("UIRethemedLoadGame", () => UIRethemedLoadGameMod.Settings.openSettings);

    private static Vector2 scroll;
    private static float contentHeight = 300f;

    private static UIRethemedLoadGameSettings Settings => UIRethemedLoadGameMod.Settings;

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
        return Cards.Card(y, width, "The page", CoreWidgets.Icon("folder"),
            "UIRethemedLoadGame_Settings_Dialog".Translate().ToString(), Summary(), Card);
    }

    private static string Summary()
    {
        return Settings.loadGame
            ? "UIRethemedLoadGame_Settings_On".Translate().ToString()
            : "UIRethemedLoadGame_Settings_Off".Translate().ToString();
    }

    private static void Card(Listing_Standard listing)
    {
        bool on = Settings.loadGame;
        if (SettingsCards.Tick(listing, "UIRethemedLoadGame_Settings_Theme".Translate().ToString(), ref on,
                "UIRethemedLoadGame_Settings_ThemeTip".Translate().ToString()))
        {
            Settings.loadGame = on;
        }
        SettingsCards.Hint(listing, "UIRethemedLoadGame_Settings_Hint".Translate().ToString());
    }
}
