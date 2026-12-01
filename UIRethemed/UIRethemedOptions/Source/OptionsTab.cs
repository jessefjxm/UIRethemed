using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace UIRethemedOptions;

/// <summary>
/// The options window: Core's window, title bar and panel, a list of the game's own categories down
/// the left, the category's own rows on the right (drawn by the game, so every option keeps working
/// and every mod's category appears), and the OK button. The rows themselves are Core's: the mod
/// re-themes the three list rows the game's options are made of while this window draws.
/// </summary>
[StaticConstructorOnStartup]
internal static class OptionsTab
{
    public const string Part = "Options window";

    private const float TitleHeight = 40f;
    private const float Pad = 6f;
    private const float SideWidth = 208f;
    private const float RowHeight = 44f;
    private const float RowGap = 4f;
    private const float FooterHeight = 40f;

    private static readonly MethodInfo DoOptions = AccessTools.Method(typeof(Dialog_Options), "DoOptions");
    private static readonly FieldInfo HasModSettings = AccessTools.Field(typeof(Dialog_Options), "hasModSettings");
    private static readonly bool Ready = DoOptions != null;

    private static readonly List<OptionCategoryDef> categories = new List<OptionCategoryDef>();
    private static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();

    private static float openedAt;
    private static Vector2 sideScroll;

    private static UIRethemedOptionsSettings Settings => UIRethemedOptionsMod.Settings;

    public static bool On => Settings != null && Settings.optionsWindow && Ready && !Failsafe.Failed(Part);

    private static float Age
    {
        get
        {
            if (!ThemeMotion.On)
            {
                return float.MaxValue;
            }
            return ThemeMotion.Now - openedAt;
        }
    }

    public static Vector2 Size
    {
        get
        {
            float width = Mathf.Clamp(Settings.width, 760f, Mathf.Max(760f, UI.screenWidth - 20f));
            float height = Mathf.Clamp(Settings.height, 520f, Mathf.Max(520f, UI.screenHeight - 40f));
            return new Vector2(width, height);
        }
    }

    public static void Opened()
    {
        openedAt = ThemeMotion.Now;
        sideScroll = Vector2.zero;
    }

    public static bool Draw(Dialog_Options window, Rect inRect)
    {
        Failsafe.Watch();
        Rect screen = new Rect(0f, 0f, inRect.width, inRect.height);
        try
        {
            Rounded.WindowBackground(screen, Corners.All);
            Rect inner = GenUI.ContractedBy(screen, Pad);
            Rect bar = new Rect(inner.x, inner.y, inner.width, TitleHeight);
            string title = "Options".Translate().ToString();
            CoreWidgets.TitleBar(bar, OptionsWidgets.Title, title, Age,
                () => Failsafe.Later(() => window.Close()),
                () => Failsafe.Later(() => Find.WindowStack.Add(new Dialog_ModSettings(UIRethemedOptionsMod.Instance))),
                "UIRethemedCore_OpenSettings".Translate().ToString(), 0f);
            float top = bar.yMax + 6f;
            Rect body = new Rect(inner.x, top, inner.width, inner.yMax - top);
            Rect footer = new Rect(body.x, body.yMax - SeriesUi.FooterBand + (SeriesUi.FooterBand - 38f) / 2f,
                body.width, 38f);
            Rect main = new Rect(body.x, body.y, body.width, body.height - SeriesUi.FooterBand - 6f);
            Rect side = new Rect(main.x, main.y, SideWidth, main.height);
            Rect content = new Rect(side.xMax + 6f, main.y, main.xMax - side.xMax - 6f, main.height);
            Sidebar(window, side);
            Content(window, content);
            Footer(footer, window);
        }
        catch (Exception ex)
        {
            Failsafe.Caught(ex);
        }
        finally
        {
            OptionsScope.On = false;
            Theme.CloseScrolls();
            Theme.Reset();
        }
        return Failsafe.Unwatch(Part);
    }

    private static void Sidebar(Dialog_Options window, Rect rect)
    {
        FillCategories(window);
        Rect panel = rect;
        Rect inner = SeriesUi.Panel(panel);
        float contentHeight = categories.Count * (RowHeight + RowGap) - RowGap;
        Rect view = Theme.BeginScroll(inner, ref sideScroll, contentHeight);
        try
        {
            for (int i = 0; i < categories.Count; i++)
            {
                OptionCategoryDef def = categories[i];
                Rect row = new Rect(view.x, view.y + i * (RowHeight + RowGap), view.width, RowHeight);
                bool selected = def == window.selectedCategory && window.selectedMod == null;
                if (SeriesUi.ChipLeft(row, def.LabelCap.ToString(), IconOf(def), selected, true,
                        "UIRethemedOptions_Settings_Goto".Translate().ToString()))
                {
                    window.selectedCategory = def;
                    window.selectedMod = null;
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }
            }
        }
        finally
        {
            Theme.EndScroll();
        }
    }

    private static void FillCategories(Dialog_Options window)
    {
        bool hasModSettings = HasModSettings != null && HasModSettings.GetValue(window) is bool b && b;
        categories.Clear();
        foreach (OptionCategoryDef def in DefDatabase<OptionCategoryDef>.AllDefs)
        {
            if (!Prefs.DevMode && def.isDev)
            {
                continue;
            }
            if (def.modContentPack == null || !def.modContentPack.IsOfficialMod)
            {
                continue;
            }
            if (def.defName == "Mods" && !hasModSettings)
            {
                continue;
            }
            categories.Add(def);
        }
        categories.SortBy(def => def.index);
        if (window.selectedCategory == null && categories.Count > 0)
        {
            window.selectedCategory = categories[0];
        }
    }

    private static void Content(Dialog_Options window, Rect rect)
    {
        OptionCategoryDef category = window.selectedCategory;
        if (category == null)
        {
            return;
        }
        Rect room;
        if (window.selectedMod != null)
        {
            Rect header = new Rect(rect.x, rect.y, rect.width, 28f);
            Theme.LabelTruncated(header, window.selectedMod.SettingsCategory(), TextAnchor.MiddleLeft, Theme.TextDim);
            room = new Rect(rect.x + 4f, header.yMax + 4f, rect.width - 8f, rect.yMax - header.yMax - 8f);
        }
        else
        {
            Rect titleBar;
            room = CoreWidgets.Panel(rect, category.LabelCap.ToString(), IconOf(category), out titleBar, 0f);
        }
        OptionsScope.On = true;
        try
        {
            if (DoOptions != null)
            {
                DoOptions.Invoke(window, new object[] { category, room });
            }
        }
        finally
        {
            OptionsScope.On = false;
        }
    }

    private static void Footer(Rect rect, Dialog_Options window)
    {
        float width = 150f;
        Rect ok = new Rect(rect.xMax - width, rect.y, width, rect.height);
        if (CoreWidgets.Button(ok, "OK".Translate().ToString(), CoreWidgets.CheckTex, Theme.HighlightGreen, true, null,
                GameFont.Small, null, false, true))
        {
            Failsafe.Later(() => window.Close());
        }
    }

    public static Texture2D IconOf(OptionCategoryDef def)
    {
        if (def == null || def.texPath.NullOrEmpty())
        {
            return null;
        }
        Texture2D icon;
        if (icons.TryGetValue(def.texPath, out icon))
        {
            return icon;
        }
        icon = ContentFinder<Texture2D>.Get(def.texPath, false);
        icons[def.texPath] = icon;
        return icon;
    }
}
