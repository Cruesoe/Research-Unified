using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ResearchUnified;

[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetReasonsForDisabledWorkType))]
public static class Patch_Pawn_GetReasonsForDisabledWorkType
{
    public static bool Prepare() => BasicUnlocksState.Enabled;

    public static void Postfix(Pawn __instance, WorkTypeDef workType, List<string> __result)
    {
        if (!BasicUnlocksState.Ready || __result == null || __instance.Faction == null || __instance.Faction != Faction.OfPlayerSilentFail)
            return;
        string reason = BasicUnlocks.WorkTypeReason(workType);
        if (reason != null && !__result.Contains(reason))
            __result.Add(reason);
    }
}
