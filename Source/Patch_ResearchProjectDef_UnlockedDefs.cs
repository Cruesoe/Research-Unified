using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ResearchUnified;

// A basic project lists the work types and designators it unlocks.
[HarmonyPatch(typeof(ResearchProjectDef), nameof(ResearchProjectDef.UnlockedDefs), MethodType.Getter)]
public static class Patch_ResearchProjectDef_UnlockedDefs
{
    public static bool Prepare() => BasicUnlocksState.Enabled;

    public static void Postfix(ResearchProjectDef __instance, List<Def> __result)
    {
        if (!BasicUnlocksState.Ready || __result == null)
            return;
        List<Def> unlocks = BasicUnlocks.UnlocksOf(__instance);
        if (unlocks != null && !__result.Contains(unlocks[0]))
            __result.InsertRange(0, unlocks);
    }
}
