using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedOptions;

/// <summary>
/// The screen being drawn, so the row patches know to draw only inside the options window and
/// leave every other list in the game alone. On only while this mod's own draw runs.
/// </summary>
internal static class OptionsScope
{
    public static bool On;
}
