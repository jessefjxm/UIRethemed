using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace UIRethemedOptions;

/// <summary>
/// The handful of pictures this window draws with, all Core's own.
/// </summary>
[StaticConstructorOnStartup]
internal static class OptionsWidgets
{
    public static readonly Texture2D Title = CoreWidgets.Icon("gear-six");
    public static readonly Texture2D Window = CoreWidgets.Icon("frame-corners");
    public static readonly Texture2D Layout = CoreWidgets.Icon("squares-four");
}
