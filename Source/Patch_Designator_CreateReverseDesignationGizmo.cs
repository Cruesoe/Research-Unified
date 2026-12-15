using HarmonyLib;
using RimWorld;
using Verse;

namespace ResearchUnified;

[HarmonyPatch(typeof(Designator), nameof(Designator.CreateReverseDesignationGizmo))]
public static class Patch_Designator_CreateReverseDesignationGizmo
{
    public static bool Prepare() => BasicUnlocksState.Enabled;

    public static void Postfix(Designator __instance, Command_Action __result)
    {
        if (!BasicUnlocksState.Ready || __result == null)
            return;
        string reason = BasicUnlocks.DesignatorReason(__instance.GetType());
        if (reason != null)
            __result.Disable(reason);
    }
}
