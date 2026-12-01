using System;
using System.Reflection;
using HarmonyLib;
using UIRethemed.Core;
using Verse;

namespace UIRethemedNewColony;

/// <summary>
/// Character Editor adds its own icon and a floating button to the character page, painted straight
/// onto the window's corner. The theme owns that page: the additions are skipped and the same editor
/// is opened from a themed chip in the page's foot instead, so nothing of the other mod's furniture
/// lands on top of ours.
/// </summary>
internal static class CharacterEditorBridge
{
    private static MethodInfo startEditor;
    private static PropertyInfo apiProperty;

    public static bool Available => startEditor != null && apiProperty != null;

    public static void Apply(Harmony harmony)
    {
        try
        {
            Type type = AccessTools.TypeByName("CharacterEditor.CEditor");
            MethodInfo draw = type == null ? null : AccessTools.Method(type, "AddCharacterEditorButton");
            if (draw != null)
            {
                harmony.Patch(draw, new HarmonyMethod(typeof(CharacterEditorBridge), nameof(Skip)));
                Log.Message("[UI Rethemed - New Colony] Character Editor's start-page additions are drawn by the theme");
            }
            // Character Editor keeps one editor instance on CEditor.API and opens it with
            // StartEditor(Pawn) (null = the current one).
            Type api = AccessTools.TypeByName("CharacterEditor.CEditor");
            apiProperty = api == null ? null : api.GetProperty("API",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            startEditor = api == null ? null : api.GetMethod("StartEditor",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                new[] { typeof(Pawn) }, null);
        }
        catch (Exception ex)
        {
            Log.Warning("[UI Rethemed - New Colony] Character Editor not bridged: " + ex.Message);
        }
    }

    private static bool Skip()
    {
        return !NewColonyScope.On;
    }

    public static void Open()
    {
        if (startEditor == null)
        {
            return;
        }
        Failsafe.Later(() =>
        {
            try
            {
                object api = apiProperty?.GetValue(null, null);
                if (api != null)
                {
                    startEditor.Invoke(api, new object[] { null });
                }
            }
            catch (Exception ex)
            {
                Failsafe.Caught(ex);
            }
        });
    }
}
