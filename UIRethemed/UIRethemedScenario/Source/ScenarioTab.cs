using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;
using Verse.Sound;
using Verse.Steam;

namespace UIRethemedScenario;

/// <summary>
/// The scenario editor's page, drawn the way the series draws a window: a lighter panel on the left
/// with the page's actions as stacked chips, the scenario's own description on the right, and the
/// page's own Back / next buttons at the foot. Everything the page does is still its own: the dialogs
/// it opens, the scenario it edits, the compatibility check before saving.
/// </summary>
internal static class ScenarioTab
{
    public const string Part = "Scenario editor";

    private const float TitleHeight = 40f;
    private const float SideWidth = 330f;
    private const float FooterWidth = 150f;

    private static readonly Texture2D TitleIcon = CoreWidgets.Icon("scroll");

    private static readonly FieldInfo CurScen = AccessTools.Field(typeof(Page_ScenarioEditor), "curScen");
    private static readonly FieldInfo Seed = AccessTools.Field(typeof(Page_ScenarioEditor), "seed");
    private static readonly FieldInfo SeedValid = AccessTools.Field(typeof(Page_ScenarioEditor), "seedIsValid");
    private static readonly FieldInfo EditMode = AccessTools.Field(typeof(Page_ScenarioEditor), "editMode");
    private static readonly FieldInfo Scroll = AccessTools.Field(typeof(Page_ScenarioEditor), "infoScrollPosition");

    private static readonly MethodInfo Randomize = AccessTools.Method(typeof(Page_ScenarioEditor), "RandomizeSeedAndScenario");
    private static readonly MethodInfo Compatible = AccessTools.Method(typeof(Page_ScenarioEditor), "CheckAllPartsCompatible");
    private static readonly MethodInfo AddPartMenu = AccessTools.Method(typeof(Page_ScenarioEditor), "OpenAddScenPartMenu");

    private static readonly MethodInfo UploadLabel = AccessTools.Method(typeof(Workshop), "UploadButtonLabel");
    private static readonly MethodInfo UploadScenario = AccessTools.Method(typeof(Workshop), "Upload");
    private static readonly MethodInfo PublishedId = AccessTools.Method(typeof(Scenario), "GetPublishedFileId");

    private static readonly MethodInfo DoBackMethod = AccessTools.Method(typeof(Page), "DoBack");
    private static readonly MethodInfo DoNextMethod = AccessTools.Method(typeof(Page), "DoNext");
    private static readonly MethodInfo CanDoBackMethod = AccessTools.Method(typeof(Page), "CanDoBack");
    private static readonly MethodInfo CanDoNextMethod = AccessTools.Method(typeof(Page), "CanDoNext");

    private static float openedAt;

    private static UIRethemedScenarioSettings Settings => UIRethemedScenarioMod.Settings;

    public static bool On => Settings != null && Settings.scenarioEditor && !Failsafe.Failed(Part);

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

    public static bool Themed(Window window)
    {
        return On && window is Page_ScenarioEditor;
    }

    public static void Opened()
    {
        openedAt = ThemeMotion.Now;
    }

    /// <summary>The whole page, drawn by this mod; the page's own DoWindowContents is skipped.</summary>
    public static void Draw(Page_ScenarioEditor page, Rect rect)
    {
        Failsafe.Watch();
        ScenarioScope.On = true;
        SeriesUi.Window(rect);
        CoreWidgets.TitleBar(new Rect(rect.x, rect.y, rect.width, TitleHeight), TitleIcon, page.PageTitle, Age,
            null,
            () => Failsafe.Later(() => Find.WindowStack.Add(new Dialog_ModSettings(UIRethemedScenarioMod.Instance))),
            "UIRethemedCore_OpenSettings".Translate().ToString(), 0f);
        Rect footer;
        Rect body = SeriesUi.Body(rect, out footer);
        body = new Rect(body.x + SeriesUi.Pad, body.y + TitleHeight + 6f, body.width - SeriesUi.Pad * 2f,
            rect.height - TitleHeight - 6f - SeriesUi.FooterHeight - SeriesUi.Pad * 2f);
        Rect side = new Rect(body.x, body.y, SideWidth, body.height);
        Rect info = new Rect(side.xMax + SeriesUi.Pad, body.y, body.xMax - side.xMax - SeriesUi.Pad, body.height);
        Rect sideBar;
        Side(page, CoreWidgets.Panel(side, "UIRethemedScenario_Tools".Translate().ToString(),
            CoreWidgets.Icon("scroll"), out sideBar, 0f));
        Info(page, info);
        if (page.GetType() == typeof(Page_ScenarioEditor))
        {
            Footer(page, rect, null, null, null);
        }
    }

    private static void Side(Page_ScenarioEditor page, Rect inner)
    {
        Scenario scenario = CurScen.GetValue(page) as Scenario;
        float y = inner.y;
        if (SeriesUi.Chip(new Rect(inner.x, y, inner.width, SeriesUi.ChipHeight), "Load".Translate().ToString()))
        {
            Find.WindowStack.Add(new Dialog_ScenarioList_Load(loaded =>
            {
                CurScen.SetValue(page, loaded);
                SeedValid.SetValue(page, false);
            }));
        }
        y += SeriesUi.ChipHeight + SeriesUi.ChipGap;
        if (SeriesUi.Chip(new Rect(inner.x, y, inner.width, SeriesUi.ChipHeight), "Save".Translate().ToString()) &&
            Compatible != null && Passes(scenario))
        {
            Find.WindowStack.Add(new Dialog_ScenarioList_Save(scenario));
        }
        y += SeriesUi.ChipHeight + SeriesUi.ChipGap;
        if (SeriesUi.Chip(new Rect(inner.x, y, inner.width, SeriesUi.ChipHeight), "RandomizeSeed".Translate().ToString()))
        {
            SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
            Randomize?.Invoke(page, null);
            SeedValid.SetValue(page, true);
        }
        y += SeriesUi.ChipHeight + SeriesUi.ChipGap + 6f;
        if (SeedValid.GetValue(page) is bool valid && valid)
        {
            SeriesUi.Caption(new Rect(inner.x, y, inner.width, 20f), "Seed".Translate().CapitalizeFirst());
            y += 22f;
            string seed = Seed.GetValue(page) as string ?? "";
            string typed = seed;
            SearchField.TextBox(new Rect(inner.x, y, inner.width, 30f), ref typed, "UIRethemedScenario_Seed",
                "UIRethemedScenario_SeedHint".Translate().ToString());
            if (typed != seed)
            {
                Seed.SetValue(page, typed);
                CurScen.SetValue(page, ScenarioMaker.GenerateNewRandomScenario(typed));
            }
            y += 30f + 10f;
        }
        else
        {
            y += 58f;
        }
        bool edit = EditMode.GetValue(page) is bool b && b;
        if (SeriesUi.TickRow(new Rect(inner.x, y, inner.width, 30f), "EditMode".Translate().CapitalizeFirst(), ref edit))
        {
            EditMode.SetValue(page, edit);
            if (edit)
            {
                SeedValid.SetValue(page, false);
            }
        }
        y += 40f;
        if (!edit)
        {
            // The column is tall and the actions are few; one quiet line explains the space instead
            // of leaving a hole.
            float room = inner.yMax - y - 8f;
            if (room > 40f)
            {
                Color old = GUI.color;
                GUI.color = Theme.TextDim;
                Widgets.Label(new Rect(inner.x + 2f, y, inner.width, 44f),
                    "UIRethemedScenario_EmptyHint".Translate().ToString());
                GUI.color = old;
            }
            return;
        }
        if (SeriesUi.Chip(new Rect(inner.x, y, inner.width, SeriesUi.ChipHeight), "AddPart".Translate().ToString()))
        {
            AddPartMenu?.Invoke(page, null);
        }
        y += SeriesUi.ChipHeight + SeriesUi.ChipGap;
        Upload(page, scenario, new Rect(inner.x, y, inner.width, SeriesUi.ChipHeight));
    }

    private static void Upload(Page_ScenarioEditor page, Scenario scenario, Rect rect)
    {
        if (scenario == null || !SteamManager.Initialized || !Passes(scenario))
        {
            return;
        }
        if (scenario.Category != ScenarioCategory.CustomLocal && scenario.Category != ScenarioCategory.SteamWorkshop)
        {
            return;
        }
        if (UploadLabel == null || UploadScenario == null || PublishedId == null)
        {
            return;
        }
        object id = PublishedId.Invoke(scenario, null);
        string label = UploadLabel.Invoke(null, new[] { id }) as string;
        if (!SeriesUi.Chip(rect, label ?? "UploadToSteamWorkshop".Translate().ToString()))
        {
            return;
        }
        AcceptanceReport report = scenario.TryUploadReport();
        if (!report.Accepted)
        {
            Messages.Message(report.Reason, MessageTypeDefOf.RejectInput, false);
            return;
        }
        SoundDefOf.Tick_High.PlayOneShotOnCamera();
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("ConfirmSteamWorkshopUpload".Translate(), () =>
        {
            SoundDefOf.Tick_High.PlayOneShotOnCamera();
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("ConfirmContentAuthor".Translate(), () =>
            {
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                UploadScenario.Invoke(null, new object[] { scenario });
            }, true));
        }, true));
    }

    private static bool Passes(Scenario scenario)
    {
        if (Compatible == null || scenario == null)
        {
            return false;
        }
        object result = Compatible.Invoke(null, new object[] { scenario });
        return result is bool ok && ok;
    }

    private static void Info(Page_ScenarioEditor page, Rect rect)
    {
        Rect infoBar;
        rect = CoreWidgets.Panel(rect, "UIRethemedScenario_Info".Translate().ToString(),
            CoreWidgets.Icon("scroll"), out infoBar, 0f);

        Scenario scenario = CurScen.GetValue(page) as Scenario;
        Vector2 scroll = Scroll.GetValue(page) is Vector2 v ? v : Vector2.zero;
        if (EditMode.GetValue(page) is bool edit && edit)
        {
            ScenarioUI.DrawScenarioEditInterface(rect, scenario, ref scroll);
        }
        else
        {
            ScenarioUI.DrawScenarioInfo(rect, scenario, ref scroll);
        }
        Scroll.SetValue(page, scroll);
    }

    /// <summary>
    /// The page's foot: Back on the left, the action that moves on at the right, the page's own middle
    /// button between them, and the game's keys for both.
    /// </summary>
    public static void Footer(Page_ScenarioEditor page, Rect window, string nextLabel, string midLabel, Action midAct)
    {
        SeriesUi.FooterBar(window, SeriesUi.FooterBand);
        const float fh = 38f;
        Rect footer = new Rect(window.x + SeriesUi.Pad, window.yMax - SeriesUi.FooterBand + (SeriesUi.FooterBand - fh) / 2f,
            window.width - SeriesUi.Pad * 2f, fh);
        if (SeriesUi.Chip(new Rect(footer.x, footer.y, FooterWidth, footer.height), "Back".Translate().ToString()))
        {
            Back(page);
        }
        string label = nextLabel.NullOrEmpty() ? "Next".Translate().ToString() : nextLabel;
        if (SeriesUi.Primary(new Rect(footer.xMax - FooterWidth, footer.y, FooterWidth, footer.height), label))
        {
            Next(page);
        }
        if (!midLabel.NullOrEmpty())
        {
            Rect middle = new Rect(Mathf.Round(footer.center.x - FooterWidth / 2f), footer.y, FooterWidth, footer.height);
            if (SeriesUi.Chip(middle, midLabel))
            {
                midAct?.Invoke();
            }
        }
        if (CanDoBackMethod != null && CanDoNextMethod != null)
        {
            if (KeyBindingDefOf.Cancel.KeyDownEvent)
            {
                if ((bool)CanDoBackMethod.Invoke(page, null))
                {
                    Back(page);
                }
            }
            if (KeyBindingDefOf.Accept.KeyDownEvent && (bool)CanDoNextMethod.Invoke(page, null))
            {
                Next(page);
            }
        }
    }

    private static void Back(Page_ScenarioEditor page)
    {
        if (CanDoBackMethod != null && (bool)CanDoBackMethod.Invoke(page, null))
        {
            DoBackMethod.Invoke(page, null);
        }
    }

    private static void Next(Page_ScenarioEditor page)
    {
        if (CanDoNextMethod != null && (bool)CanDoNextMethod.Invoke(page, null))
        {
            DoNextMethod.Invoke(page, null);
        }
    }

    public static void Done()
    {
        ScenarioScope.On = false;
        Theme.CloseScrolls();
        Theme.Reset();
        Failsafe.Unwatch(Part);
    }
}
