using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ResearchUnified;

[HarmonyPatch(typeof(Pawn), nameof(Pawn.CombinedDisabledWorkTags), MethodType.Getter)]
public static class Patch_Pawn_CombinedDisabledWorkTags
{
    public static bool Prepare() => BasicUnlocksState.Enabled;

    public static void Postfix(Pawn __instance, ref WorkTags __result)
    {
        if (BasicUnlocksState.Ready && __instance.Faction != null && __instance.Faction == Faction.OfPlayerSilentFail)
            __result |= BasicUnlocks.LockedTags();
    }
}
