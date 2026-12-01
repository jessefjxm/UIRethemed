using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedScenario;

/// <summary>
/// On only while the scenario editor draws, so the widget patches below leave every other page and
/// window in the game alone.
/// </summary>
internal static class ScenarioScope
{
    public static bool On;
}
