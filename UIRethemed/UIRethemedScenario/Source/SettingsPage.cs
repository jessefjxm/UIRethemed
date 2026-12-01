using System;
using System.Collections.Generic;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedScenario;

/// <summary>
/// This mod's own settings, as folding cards like the rest of the series.
/// </summary>
[StaticConstructorOnStartup]
internal static class SettingsPage
{
    private static readonly SettingsCards Cards =
        new SettingsCards("UIRethemedScenario", () => UIRethemedScenarioMod.Settings.openSettings);

    private static readonly Texture2D PageTex = CoreWidgets.Icon("scroll");

    private static Vector2 scroll;
    private static float contentHeight = 300f;

    private static UIRethemedScenarioSettings Settings => UIRethemedScenarioMod.Settings;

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
        y = Cards.Card(y, width, "The page", PageTex,
            "UIRethemedScenario_Settings_Page".Translate().ToString(), Summary(), PageCard);
        return y;
    }

    private static string Summary()
    {
        return Settings.scenarioEditor
            ? "UIRethemedScenario_Settings_On".Translate().ToString()
            : "UIRethemedScenario_Settings_Off".Translate().ToString();
    }

    private static void PageCard(Listing_Standard listing)
    {
        bool on = Settings.scenarioEditor;
        if (SettingsCards.Tick(listing, "UIRethemedScenario_Settings_Theme".Translate().ToString(), ref on,
                "UIRethemedScenario_Settings_ThemeTip".Translate().ToString()))
        {
            Settings.scenarioEditor = on;
        }
        SettingsCards.Hint(listing, "UIRethemedScenario_Settings_Hint".Translate().ToString());
    }
}
