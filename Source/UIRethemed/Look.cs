using System;
using RimWorld;
using UIRethemed.Core;
using Verse;

namespace ResearchUnifiedUIRethemed;

internal static class Look
{
    public const string Part = "ResearchUnified.Window";

    // True only while the vanilla research window itself draws its contents themed, so windows built on it stay vanilla.
    public static bool Drawing;

    public static bool Enabled => !Failsafe.Failed(Part);

    public static bool On => Drawing && Enabled;

    public static bool IsVanillaWindow(Window window) => window != null && window.GetType() == typeof(MainTabWindow_Research);

    public static void Caught(Exception ex)
    {
        Failsafe.Caught(ex);
        Theme.Reset();
    }

    public static void Fail(Exception ex)
    {
        Failsafe.Fail(Part, ex.ToString());
        Theme.Reset();
    }
}
