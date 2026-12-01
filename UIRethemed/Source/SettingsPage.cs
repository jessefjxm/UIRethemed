using System.Collections.Generic;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedMainMenu;

/// <summary>
/// This mod's own settings, as folding cards like the rest of the series.
/// </summary>
[StaticConstructorOnStartup]
internal static class SettingsPage
{
    private static readonly SettingsCards Cards =
        new SettingsCards("UIRethemedMainMenu", () => UIRethemedMainMenuMod.Settings.openSettings);

    private static Vector2 scroll;
    private static float contentHeight = 300f;

    private static UIRethemedMainMenuSettings Settings => UIRethemedMainMenuMod.Settings;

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
        y = Cards.Card(y, width, "The menu", MainMenuTab.Icon(),
            "UIRethemedMainMenu_Settings_Menu".Translate().ToString(), Summary(), MenuCard);
        return y;
    }

    private static string Summary()
    {
        return Settings.mainMenu
            ? "UIRethemedMainMenu_Settings_On".Translate().ToString()
            : "UIRethemedMainMenu_Settings_Off".Translate().ToString();
    }

    private static void MenuCard(Listing_Standard listing)
    {
        bool on = Settings.mainMenu;
        if (SettingsCards.Tick(listing, "UIRethemedMainMenu_Settings_Theme".Translate().ToString(), ref on,
                "UIRethemedMainMenu_Settings_ThemeTip".Translate().ToString()))
        {
            Settings.mainMenu = on;
        }
        SettingsCards.Hint(listing, "UIRethemedMainMenu_Settings_Hint".Translate().ToString());
    }
}
