using HarmonyLib;
using RimWorld;
using Verse;

namespace ResearchUnified;

// Designations a basic project unlocks are refused until it's finished.
[HarmonyPatch(typeof(DesignationManager), nameof(DesignationManager.AddDesignation))]
public static class Patch_DesignationManager_AddDesignation
{
    public static bool Prepare() => BasicUnlocksState.Enabled;

    public static bool Prefix(Designation newDes)
    {
        if (!BasicUnlocksState.Ready || Scribe.mode != LoadSaveMode.Inactive)
            return true;
        string reason = BasicUnlocks.DesignationReason(newDes?.def);
        if (reason == null)
            return true;
        Messages.Message(reason, MessageTypeDefOf.RejectInput, historical: false);
        return false;
    }
}
