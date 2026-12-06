using HarmonyLib;
using RimWorld;

namespace ResearchUnified;

[HarmonyPatch(typeof(WorkGiver_GrowerSow), "ExtraRequirements")]
public static class Patch_WorkGiver_GrowerSow_ExtraRequirements
{
    public static void Postfix(IPlantToGrowSettable settable, ref bool __result)
    {
        if (__result && SowResearch.FirstMissing(settable.GetPlantDefToGrow()) != null)
            __result = false;
    }
}
