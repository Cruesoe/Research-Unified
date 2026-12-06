using System;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace ResearchUnifiedUIRethemed;

internal static class WindowChrome
{
    private const float WindowMargin = 6f;
    private const float TitleBarHeight = 40f;
    // Keeps vanilla's 18px margin around the contents.
    private const float ContentInset = Window.StandardMargin - WindowMargin;

    private static readonly Action Close = () => Find.MainTabsRoot.EscapeCurrentTab();

    private static float openedAt;
    private static bool groupOpen;

    private static bool Applies(Window window) => Look.IsVanillaWindow(window) && Look.Enabled;

    public static void MarginPostfix(Window __instance, ref float __result)
    {
        if (Applies(__instance)) __result = WindowMargin;
    }

    public static void InitialSizePostfix(MainTabWindow_Research __instance, ref Vector2 __result)
    {
        if (Applies(__instance)) __result.y = Mathf.Min(__result.y + TitleBarHeight + 2f * ContentInset, UI.screenHeight - 35);
    }

    public static void PostOpenPostfix()
    {
        openedAt = Time.realtimeSinceStartup;
    }

    public static void InnerWindowOnGUIPrefix(Window __instance)
    {
        if (!Look.IsVanillaWindow(__instance)) return;
        bool on = Look.Enabled;
        __instance.doWindowBackground = !on;
        if (!on) return;
        Failsafe.Watch();
        try
        {
            Rounded.WindowBackground(__instance.windowRect.AtZero());
        }
        catch (Exception ex)
        {
            Look.Caught(ex);
        }
        Failsafe.Unwatch(Look.Part);
    }

    public static void DoWindowContentsPrefix(MainTabWindow_Research __instance, ref Rect inRect)
    {
        groupOpen = false;
        Look.Drawing = false;
        if (!Applies(__instance)) return;
        Failsafe.Watch();
        try
        {
            float age = ThemeMotion.On ? Time.realtimeSinceStartup - openedAt : float.MaxValue;
            CoreWidgets.TitleBar(new Rect(0f, 0f, inRect.width, TitleBarHeight), WindowLook.TitleIcon, MainButtonDefOf.Research.LabelCap, age, Close);
        }
        catch (Exception ex)
        {
            Look.Caught(ex);
        }
        if (!Failsafe.Unwatch(Look.Part)) return;
        var content = new Rect(ContentInset, TitleBarHeight + ContentInset,
            inRect.width - 2f * ContentInset, inRect.height - TitleBarHeight - 2f * ContentInset);
        Widgets.BeginGroup(content);
        groupOpen = true;
        Look.Drawing = true;
        inRect = content.AtZero();
    }

    public static void DoWindowContentsFinalizer()
    {
        Look.Drawing = false;
        if (!groupOpen) return;
        groupOpen = false;
        Widgets.EndGroup();
    }
}
