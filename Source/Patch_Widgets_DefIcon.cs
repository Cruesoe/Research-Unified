using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ResearchUnified;

[HarmonyPatch(typeof(Widgets), nameof(Widgets.DefIcon))]
public static class Patch_Widgets_DefIcon
{
    public static bool Prepare() => BasicUnlocksState.Enabled;

    public static void Postfix(Rect rect, Def def, float scale, Material material, float alpha)
    {
        if (def is BasicUnlockDef unlock && unlock.icon != null)
            Widgets.DrawTextureFitted(rect, unlock.icon, scale, material, alpha);
    }
}
