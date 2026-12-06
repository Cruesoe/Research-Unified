using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace ResearchUnified;

[HarmonyPatch(typeof(WorkGiver_GrowerSow), nameof(WorkGiver_GrowerSow.JobOnCell))]
public static class Patch_WorkGiver_GrowerSow_JobOnCell
{
    public static bool Prefix(Pawn pawn, IntVec3 c, ref Job __result)
    {
        ResearchProjectDef missing = SowResearch.FirstMissing(WorkGiver_Grower.CalculateWantedPlantDef(c, pawn.Map));
        if (missing == null)
            return true;
        JobFailReason.Is("ResearchUnified_SowNeedsResearch".Translate(missing.LabelCap));
        __result = null;
        return false;
    }
}
