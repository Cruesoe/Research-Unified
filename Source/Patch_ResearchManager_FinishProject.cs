using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ResearchUnified;

// Finishing a basic project refreshes the player's pawns.
[HarmonyPatch(typeof(ResearchManager), nameof(ResearchManager.FinishProject))]
public static class Patch_ResearchManager_FinishProject
{
    public static bool Prepare() => BasicUnlocksState.Enabled;

    public static void Postfix(ResearchProjectDef proj)
    {
        if (BasicUnlocksState.Ready && BasicUnlocks.IsBasic(proj))
            BasicUnlocks.RefreshPawns();
    }
}
