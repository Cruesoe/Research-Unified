using HarmonyLib;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace ResearchUnifiedUIRethemed;

// Research: Organized and UI Rethemed - Research draw the research window themselves.
[StaticConstructorOnStartup]
internal static class WindowLook
{
    public static readonly Texture2D TitleIcon = CoreWidgets.Icon("flask");

    static WindowLook()
    {
        if (ModsConfig.IsActive("cruesoe.research.organized") || ModsConfig.IsActive("LazyFridayStudio.UIRethemed.Research"))
            return;
        Patches.Apply(new Harmony("cruesoe.research.unified.uirethemed"));
    }
}
