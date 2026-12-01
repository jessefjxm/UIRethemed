using System.Collections.Generic;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedModsConfig;

/// <summary>
/// This mod's own settings, as folding cards like the rest of the series.
/// </summary>
[StaticConstructorOnStartup]
internal static class SettingsPage
{
    private static readonly SettingsCards Cards =
        new SettingsCards("UIRethemedModsConfig", () => UIRethemedModsConfigMod.Settings.openSettings);

    private static Vector2 scroll;
    private static float contentHeight = 300f;

    private static UIRethemedModsConfigSettings Settings => UIRethemedModsConfigMod.Settings;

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
        return Cards.Card(y, width, "The page", CoreWidgets.Icon("sliders"),
            "UIRethemedModsConfig_Settings_Page".Translate().ToString(), Summary(), Card);
    }

    private static string Summary()
    {
        return Settings.modsConfig
            ? "UIRethemedModsConfig_Settings_On".Translate().ToString()
            : "UIRethemedModsConfig_Settings_Off".Translate().ToString();
    }

    private static void Card(Listing_Standard listing)
    {
        bool on = Settings.modsConfig;
        if (SettingsCards.Tick(listing, "UIRethemedModsConfig_Settings_Theme".Translate().ToString(), ref on,
                "UIRethemedModsConfig_Settings_ThemeTip".Translate().ToString()))
        {
            Settings.modsConfig = on;
        }
        SettingsCards.Hint(listing, "UIRethemedModsConfig_Settings_Hint".Translate().ToString());
    }
}
