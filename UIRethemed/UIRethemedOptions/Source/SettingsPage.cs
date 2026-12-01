using System;
using System.Collections.Generic;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedOptions;

/// <summary>
/// This mod's own settings, as folding cards like the rest of the series.
/// </summary>
[StaticConstructorOnStartup]
internal static class SettingsPage
{
    private static readonly SettingsCards Cards =
        new SettingsCards("UIRethemedOptions", () => UIRethemedOptionsMod.Settings.openSettings);

    private static Vector2 scroll;
    private static float contentHeight = 420f;

    private static UIRethemedOptionsSettings Settings => UIRethemedOptionsMod.Settings;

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
        y = Cards.Card(y, width, "The window", OptionsWidgets.Window,
            "UIRethemedOptions_Settings_Window".Translate().ToString(), Summary(), WindowCard);
        return y;
    }

    private static string Summary()
    {
        return Settings.optionsWindow
            ? "UIRethemedOptions_Settings_On".Translate().ToString()
            : "UIRethemedOptions_Settings_Off".Translate().ToString();
    }

    private static void WindowCard(Listing_Standard listing)
    {
        bool on = Settings.optionsWindow;
        if (SettingsCards.Tick(listing, "UIRethemedOptions_Settings_Theme".Translate().ToString(), ref on,
                "UIRethemedOptions_Settings_ThemeTip".Translate().ToString()))
        {
            Settings.optionsWindow = on;
        }
        SettingsCards.Hint(listing, "UIRethemedOptions_Settings_Hint".Translate().ToString());
        Cards.Slider(listing, "UIRethemedOptions_Settings_Width".Translate().ToString(),
            "UIRethemedOptions_Settings_WidthTip".Translate().ToString(), Settings.width, 760f, 1600f, 10f,
            value => Mathf.RoundToInt(value) + " px", 1040f, value => Settings.width = Mathf.RoundToInt(value));
        Cards.Slider(listing, "UIRethemedOptions_Settings_Height".Translate().ToString(),
            "UIRethemedOptions_Settings_HeightTip".Translate().ToString(), Settings.height, 520f, 1100f, 10f,
            value => Mathf.RoundToInt(value) + " px", 740f, value => Settings.height = Mathf.RoundToInt(value));
    }
}
