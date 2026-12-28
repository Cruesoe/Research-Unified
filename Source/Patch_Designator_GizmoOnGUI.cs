using HarmonyLib;
using RimWorld;
using Verse;

namespace ResearchUnified;

// Designators a basic project unlocks are greyed out until it's finished.
[HarmonyPatch(typeof(Designator), nameof(Designator.GizmoOnGUI))]
public static class Patch_Designator_GizmoOnGUI
{
    private static readonly AccessTools.FieldRef<Gizmo, bool> Disabled = AccessTools.FieldRefAccess<Gizmo, bool>("disabled");

    public static bool Prepare() => BasicUnlocksState.Enabled;

    public static void Prefix(Designator __instance)
    {
        if (!BasicUnlocksState.Ready)
            return;
        string reason = BasicUnlocks.DesignatorReason(__instance.GetType());
        if (reason != null)
            __instance.Disable(reason);
        else if (BasicUnlocks.IsReason(__instance.disabledReason))
        {
            Disabled(__instance) = false;
            __instance.disabledReason = null;
        }
    }
}
