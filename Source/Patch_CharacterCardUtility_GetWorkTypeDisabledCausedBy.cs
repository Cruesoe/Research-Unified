using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ResearchUnified;

[HarmonyPatch(typeof(CharacterCardUtility), "GetWorkTypeDisabledCausedBy")]
public static class Patch_CharacterCardUtility_GetWorkTypeDisabledCausedBy
{
    public static bool Prepare() => BasicUnlocksState.Enabled;

    public static void Postfix(Pawn pawn, WorkTags workTag, ref string __result)
    {
        if (!BasicUnlocksState.Ready || pawn.Faction == null || pawn.Faction != Faction.OfPlayerSilentFail)
            return;
        string reason = BasicUnlocks.TagReason(workTag);
        if (reason != null && (__result == null || !__result.Contains(reason)))
            __result = __result.NullOrEmpty() ? reason + "\n" : __result + "\n" + reason + "\n";
    }
}
