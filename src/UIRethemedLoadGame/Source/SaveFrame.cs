using System;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedLoadGame;

/// <summary>
/// The geometry the theme imposes on RimSaves' own drawing. RimSaves lays the dialog out from the
/// rect it is handed, so the theme cannot move its individual widgets; what it can do is give that
/// rect the right height, put a panel behind the list, and move the widgets that sit on the foot row
/// (open folder, save count, settings logo) into the theme's own foot line.
/// </summary>
[StaticConstructorOnStartup]
internal static class LoadGameLayout
{
    /// <summary>The title bar, and the six pixels between it and the content.</summary>
    public const float ContentTop = 46f;

    /// <summary>The rect RimSaves gets ends this far above the foot row.</summary>
    public const float FootReserve = 60f;

    /// <summary>The foot row: 40 px tall, its centre 45 px above the window's bottom.</summary>
    public const float FootRowHeight = 40f;
    public const float FootFromBottom = 45f;

    public static bool Active;
    public static bool SaveMode;
    public static bool MovingLabel;
    public static bool ThemeDrawing;
    public static Rect Content;
    public static float FootY;
    public static Rect FolderRect;
    public static Rect SettingsRect;

    private static Texture2D previewMask;

    /// <summary>
    /// The mask drawn over the preview: transparent inside the rounded rect, the window's own colour
    /// in the four corner triangles. It works for any preview texture, including the non-readable
    /// "NO PREVIEW AVAILABLE" one.
    /// </summary>
    public static Texture2D PreviewMask
    {
        get
        {
            if (previewMask != null)
            {
                return previewMask;
            }
            const int size = 64;
            const int radius = 2;
            Color bg = Theme.BG;
            bg.a = 1f;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int cx = x < radius ? radius : (x >= size - radius ? size - 1 - radius : -1);
                    int cy = y < radius ? radius : (y >= size - radius ? size - 1 - radius : -1);
                    bool outside = false;
                    if (cx >= 0 && cy >= 0)
                    {
                        float dx = x - cx;
                        float dy = y - cy;
                        outside = dx * dx + dy * dy > radius * radius;
                    }
                    pixels[y * size + x] = outside ? bg : clear;
                }
            }
            previewMask = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            previewMask.SetPixels(pixels);
            previewMask.Apply();
            return previewMask;
        }
    }

    public static void Begin(Rect window, Rect content, bool saveMode)
    {
        Active = true;
        Content = content;
        FootY = content.height + 16f;
        // These three are drawn by RimSaves inside the (8, 46) GUI group, so their rects are in the
        // group's own coordinates: the theme's window-space foot line is FootY, the group adds
        // ContentTop back, and the matrix adds 8 to x.
        FolderRect = new Rect(4f, FootY - ContentTop + (FootRowHeight - 32f) / 2f, 32f, 32f);
        SettingsRect = new Rect(window.width - SeriesUi.Pad - 150f - 8f - 40f - 8f, FootY - ContentTop, 40f, 40f);
    }

    public static void End()
    {
        Active = false;
        SaveMode = false;
        MovingLabel = false;
    }

    /// <summary>
    /// The list plate. Load: bottom 652 (the info panel's bottom). Save: bottom 600, so the
    /// save-name field / save button row at 604 is not covered by the list (the 2026-12-03 bug).
    /// </summary>
    public static Rect ListRect()
    {
        float windowBottom = SaveMode ? 603f : ContentTop + 230f + (400f - 24f);
        float localBottom = windowBottom - ContentTop;
        return new Rect(340f, 70f, Content.width - 340f, localBottom - 70f);
    }

    /// <summary>
    /// The plate's fill goes under RimSaves' rows. The outline is drawn again after RimSaves (see
    /// DrawListBorder); the scroll bar is the theme's own now, so nothing paints over the corners.
    /// </summary>
    public static void DrawListPanel()
    {
        Rect list = ListRect();
        Rounded.Fill(list, Color.Lerp(Theme.BG, Theme.BGLight, 0.12f));
    }

    public static void DrawListBorder()
    {
        Rounded.Border(ListRect(), SeriesUi.PanelEdge);
    }

    /// <summary>The info column's outline, redrawn after RimSaves.</summary>
    public static void DrawInfoBorder()
    {
        float height = 400f - (SaveMode ? 20f : 24f) - (SaveMode ? 50f : 0f);
        Rounded.Border(new Rect(0f, 230f, 335f, height),
            new Color(0.55f, 0.58f, 0.6f, 0.55f));
    }

    // ---- the theme's own scroll bar ------------------------------------------------------------

    private const float ScrollBarWidth = 6f;

    public static bool Scrolling;
    public static Rect ScrollOutRect;
    public static Rect ScrollViewRect;
    public static Vector2 ScrollValue;
    private static float scrollPending = float.NaN;
    private static bool scrollDragging;
    private static float scrollDragMouseY;
    private static float scrollDragValue;

    /// <summary>
    /// RimSaves' list stops 36 px above the plate's bottom. The plate is the player's JSON box
    /// (bottom 652), so the scroll view is given that whole height; the info view is left alone.
    /// The vanilla bar (a black strip that eats the plate's right corners) is replaced with the
    /// theme's thin track: skip Widgets.BeginScrollView and start the clip ourselves.
    /// </summary>
    /// <summary>
    /// Called from RimSaves' DoWindowContents (via transpiler) instead of Widgets.BeginScrollView.
    /// RimSaves computes the list outRect from its own inRect before the theme prefix runs, so the
    /// list scroll view would otherwise extend under the save row; clamp it here at the source.
    /// </summary>
    public static void BeginScrollViewClamped(Rect outRect, ref Vector2 scrollPosition, Rect viewRect, bool showScrollbars)
    {
        Log.Message("[UIRL-STEP] wrapper out=" + outRect + " scope=" + LoadGameScope.On + " active=" + Active + " save=" + SaveMode);
        // RimSaves' list call arrives before the theme's Begin sets LoadGameScope/Active/SaveMode,
        // and its width is 660 (the theme plate is 680). Clamp by the x/y signature instead:
        // the list outRect is (340, 70, ..., 484); 487 is the theme's 603-bottom list height.
        if (Mathf.Abs(outRect.x - 340f) <= 1f && outRect.y < 80f && outRect.width >= 600f)
        {
            outRect.height = 487f;
        }
        Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect, showScrollbars);
    }

    public static bool BeginScrollPrefix3(Rect outRect, ref Vector2 scrollPosition, Rect viewRect)
    {
        return BeginScrollPrefix(outRect, ref scrollPosition, viewRect, true);
    }

    public static bool BeginScrollPrefix(Rect outRect, ref Vector2 scrollPosition, Rect viewRect,
        bool showScrollbars)
    {
        if (LoadGameScope.On || Active)
        {
            Log.Message("[UIRL-DBG] begin out=" + outRect + " list=" + ListRect() + " scope=" + LoadGameScope.On + " active=" + Active + " save=" + SaveMode);
        }
        if (!LoadGameScope.On || !Active)
        {
            return true;
        }
        bool list = Mathf.Abs(outRect.x - ListRect().x) <= 1f &&
                    Mathf.Abs(outRect.width - ListRect().width) <= 2f && outRect.y < 80f;
        bool info = outRect.x <= 10f && outRect.width >= 300f && outRect.width <= 350f;
        if (!list && !info)
        {
            return true;
        }
        if (list)
        {
            outRect.height = ListRect().height;
            Log.Message("[UIRL-DBG] list out=" + outRect + " listRect=" + ListRect() + " save=" + SaveMode);
        }
        if (!float.IsNaN(scrollPending))
        {
            scrollPosition.y = scrollPending;
            scrollPending = float.NaN;
        }
        scrollPosition = GUI.BeginScrollView(outRect, scrollPosition, viewRect, GUIStyle.none, GUIStyle.none);
        Scrolling = true;
        ScrollOutRect = outRect;
        ScrollViewRect = viewRect;
        ScrollValue = scrollPosition;
        return false;
    }

    public static bool EndScrollPrefix()
    {
        if (!Scrolling)
        {
            return true;
        }
        GUI.EndScrollView();
        Scrolling = false;
        DrawThemedScroll();
        return false;
    }

    private static void DrawThemedScroll()
    {
        if (ScrollViewRect.height <= ScrollOutRect.height + 1f)
        {
            return;
        }
        Rect track = new Rect(ScrollOutRect.xMax - ScrollBarWidth - 3f, ScrollOutRect.y + 4f,
            ScrollBarWidth, ScrollOutRect.height - 8f);
        float maxScroll = ScrollViewRect.height - ScrollOutRect.height;
        float thumbHeight = Mathf.Clamp(track.height * ScrollOutRect.height / ScrollViewRect.height,
            24f, track.height);
        float t = Mathf.Clamp01(ScrollValue.y / maxScroll);
        Rect thumb = new Rect(track.x, track.y + (track.height - thumbHeight) * t, track.width, thumbHeight);
        Rounded.Fill(track, Color.Lerp(Theme.BG, Theme.BGLight, 0.55f));
        Rounded.Fill(thumb, Theme.HighlightGray);

        if (Event.current.type == EventType.MouseDown && Mouse.IsOver(thumb))
        {
            scrollDragging = true;
            scrollDragMouseY = Event.current.mousePosition.y;
            scrollDragValue = ScrollValue.y;
            Event.current.Use();
        }
        if (scrollDragging && Event.current.type == EventType.MouseDrag)
        {
            float travel = track.height - thumbHeight;
            if (travel > 1f)
            {
                float delta = (Event.current.mousePosition.y - scrollDragMouseY) * maxScroll / travel;
                scrollPending = Mathf.Clamp(scrollDragValue + delta, 0f, maxScroll);
                Event.current.Use();
            }
        }
        if (scrollDragging && Event.current.rawType == EventType.MouseUp)
        {
            scrollDragging = false;
        }
    }

    public static Dialog_FileList SaveDialog;

    /// <summary>
    /// The save dialog's name/save row, drawn after RimSaves so the original 400-wide field and
    /// its 600-wide button (which are inlined inside RimSaves) are covered and replaced with the
    /// workbench row: field (9,613,412), button (432,613,592).
    /// </summary>
    public static void DrawSaveRow()
    {
        if (!SaveMode || SaveDialog == null)
        {
            return;
        }
        // Hard clip: whatever RimSaves' list scroll view drew below the list plate (604) is
        // covered before the name/save row is drawn, so a stale/uncut scroll view can never
        // overlap the 613 row.
        Color oldColor = GUI.color;
        GUI.color = Theme.BG;
        GUI.DrawTexture(new Rect(0f, 604f, 1028f, 51f), BaseContent.WhiteTex);
        GUI.color = oldColor;
        var nameField = AccessTools.Field(typeof(Dialog_FileList), "typingName");
        string name = nameField != null ? (string)nameField.GetValue(SaveDialog) : "";
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.SetNextControlName("MapNameField");
        string typed = Widgets.TextField(new Rect(9f, 613f, 412f, 35f), name, 50);
        if (nameField != null && typed.Length <= 50)
        {
            nameField.SetValue(SaveDialog, typed);
        }
        // Draw the button ourselves: the chip's face/label otherwise come out inset and left.
        Rect saveButton = new Rect(432f, 613f, 592f, 35f);
        bool over = Mouse.IsOver(saveButton);
        Rounded.Fill(saveButton, Color.Lerp(Theme.BG, Theme.HighlightGray, 0.14f + (over ? 0.06f : 0f)));
        Rounded.Border(saveButton, Theme.HighlightGray);
        Text.Anchor = TextAnchor.MiddleCenter;
        bool wasTheme = ThemeDrawing;
        ThemeDrawing = true;
        try
        {
            Widgets.Label(saveButton, "SaveGameButton".Translate());
        }
        finally
        {
            ThemeDrawing = wasTheme;
        }
        if (Widgets.ButtonInvisible(saveButton))
        {
            if (typed.NullOrEmpty())
            {
                Messages.Message("NeedAName".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            }
            else
            {
                var method = AccessTools.Method(SaveDialog.GetType(), "DoFileInteraction");
                if (method != null)
                {
                    method.Invoke(SaveDialog, new object[] { typed.Trim() });
                }
            }
        }
        Text.Anchor = TextAnchor.UpperLeft;
    }

    /// <summary>
    /// RimSaves draws its save count and its "|" separator at the bottom of the rect it was handed;
    /// the theme's foot row is lower, so those labels are redrawn on that line.
    /// </summary>
    public static bool MoveFootLabel(Rect rect, Action draw)
    {
        if (!Active || MovingLabel)
        {
            return false;
        }
        if (rect.y < Content.height - 45f - 1f || rect.height > 48f)
        {
            return false;
        }
        MovingLabel = true;
        try
        {
            draw();
        }
        finally
        {
            MovingLabel = false;
        }
        return true;
    }

    public static Rect FootLabelRect(Rect source)
    {
        // Drawn by RimSaves inside the group, so the group's ContentTop has to come back out.
        return new Rect(source.x, FootY - ContentTop, source.width, FootRowHeight);
    }
}

/// <summary>
/// RimSaves' icon widgets (search, folder, add/edit/move/delete, the row's gear/arrow/delete and the
/// open-folder / settings glyphs on the foot) all go through ButtonImage. The theme redraws the small
/// ones as its icon chips; the 335x220 preview gets the rounded treatment; and the two foot glyphs are
/// moved onto the theme's foot row.
/// </summary>
[HarmonyPatch(typeof(Widgets), nameof(Widgets.ButtonImage),
    new[] { typeof(Rect), typeof(Texture2D), typeof(Color), typeof(Color), typeof(bool), typeof(string) })]
internal static class Patch_Widgets_ButtonImage_Themed
{
    private static bool Prefix(Rect butRect, Texture2D tex, Color baseColor, Color mouseoverColor,
        bool doMouseoverSound, string tooltip, ref bool __result)
    {
        if (!LoadGameScope.On || !LoadGameLayout.Active)
        {
            return true;
        }
        if (butRect.width >= 300f && butRect.height >= 200f)
        {
            GUI.DrawTexture(butRect, tex);
            GUI.DrawTexture(butRect, LoadGameLayout.PreviewMask, ScaleMode.StretchToFill, true);
            Rounded.Border(butRect, SeriesUi.PanelEdge);
            __result = Widgets.ButtonInvisible(butRect, doMouseoverSound);
            return false;
        }
        if (butRect.width > 64f || butRect.height > 64f)
        {
            return true;
        }
        Rect rect = butRect;
        if (butRect.y >= LoadGameLayout.Content.height - 45f - 1f)
        {
            // RimSaves' own foot glyphs: 32 px open-folder, 40 px settings logo.
            rect = butRect.width >= 40f ? LoadGameLayout.SettingsRect : LoadGameLayout.FolderRect;
        }
        __result = SeriesUi.IconButton(rect, tex, tooltip, doMouseoverSound);
        return false;
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.Label), new[] { typeof(Rect), typeof(TaggedString) })]
internal static class Patch_Widgets_Label_Tagged_Foot
{
    private static bool Prefix(Rect rect, TaggedString label)
    {
        if (!LoadGameScope.On || !LoadGameLayout.Active || LoadGameLayout.MovingLabel ||
            LoadGameLayout.ThemeDrawing)
        {
            return true;
        }
        return !LoadGameLayout.MoveFootLabel(rect, () =>
        {
            TextAnchor oldAnchor = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleCenter;
            try
            {
                Widgets.Label(LoadGameLayout.FootLabelRect(rect), label);
            }
            finally
            {
                Text.Anchor = oldAnchor;
            }
        });
    }
}

[HarmonyPatch(typeof(Widgets), nameof(Widgets.Label), new[] { typeof(Rect), typeof(string) })]
internal static class Patch_Widgets_Label_String_Foot
{
    private static bool Prefix(Rect rect, string label)
    {
        if (!LoadGameScope.On || !LoadGameLayout.Active || LoadGameLayout.MovingLabel ||
            LoadGameLayout.ThemeDrawing)
        {
            return true;
        }
        return !LoadGameLayout.MoveFootLabel(rect, () =>
        {
            TextAnchor oldAnchor = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleCenter;
            try
            {
                Widgets.Label(LoadGameLayout.FootLabelRect(rect), label);
            }
            finally
            {
                Text.Anchor = oldAnchor;
            }
        });
    }
}
