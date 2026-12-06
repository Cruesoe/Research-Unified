using HarmonyLib;
using RimWorld;

namespace ResearchUnified;

[HarmonyPatch(typeof(MainTabWindow_Research), nameof(MainTabWindow_Research.PostOpen))]
public static class Patch_MainTabWindow_Research_PostOpen
{
    public static void Postfix() => DoubleClick.Reset();
}
