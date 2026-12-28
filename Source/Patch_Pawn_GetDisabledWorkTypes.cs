using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ResearchUnified;

// The player's pawns can't do work a basic project unlocks until it's finished.
[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetDisabledWorkTypes))]
public static class Patch_Pawn_GetDisabledWorkTypes
{
    public static bool Prepare() => BasicUnlocksState.Enabled;

    public static void Postfix(Pawn __instance, List<WorkTypeDef> __result)
    {
        if (BasicUnlocksState.Ready && __result != null && __instance.Faction != null && __instance.Faction == Faction.OfPlayerSilentFail)
            BasicUnlocks.AddLockedWorkTypes(__result);
    }
}
