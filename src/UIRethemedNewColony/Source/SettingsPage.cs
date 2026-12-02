using System.Collections.Generic;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedNewColony;

/// <summary>
/// This mod's own settings, as folding cards like the rest of the series.
/// </summary>
[StaticConstructorOnStartup]
internal static class SettingsPage
{
    private static readonly SettingsCards Cards =
        new SettingsCards("UIRethemedNewColony", () => UIRethemedNewColonyMod.Settings.openSettings);

    private static Vector2 scroll;
    private static float contentHeight = 300f;

    private static UIRethemedNewColonySettings Settings => UIRethemedNewColonyMod.Settings;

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
        y = Cards.Card(y, width, "The pages", NewColonyTab.TitleIcon(),
            "UIRethemedNewColony_Settings_Pages".Translate().ToString(), Summary(), PagesCard);
        return y;
    }

    private static string Summary()
    {
        return Settings.newColony
            ? "UIRethemedNewColony_Settings_On".Translate().ToString()
            : "UIRethemedNewColony_Settings_Off".Translate().ToString();
    }

    private static void PagesCard(Listing_Standard listing)
    {
        bool on = Settings.newColony;
        if (SettingsCards.Tick(listing, "UIRethemedNewColony_Settings_Theme".Translate().ToString(), ref on,
                "UIRethemedNewColony_Settings_ThemeTip".Translate().ToString()))
        {
            Settings.newColony = on;
        }
        SettingsCards.Hint(listing, "UIRethemedNewColony_Settings_Hint".Translate().ToString());
    }
}
