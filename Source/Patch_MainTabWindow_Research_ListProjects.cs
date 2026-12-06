using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ResearchUnified;

[HarmonyPatch(typeof(MainTabWindow_Research), "ListProjects")]
public static class Patch_MainTabWindow_Research_ListProjects
{
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        FieldInfo selected = AccessTools.Field(typeof(MainTabWindow_Research), "selectedProject");
        MethodInfo clicked = AccessTools.Method(typeof(DoubleClick), nameof(DoubleClick.Clicked));
        bool inserted = false;
        foreach (CodeInstruction instruction in instructions)
        {
            yield return instruction;
            if (!inserted && instruction.StoresField(selected))
            {
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Call, clicked);
                inserted = true;
            }
        }
        if (!inserted)
            Log.Warning("[Research: Unified] No project selection found in ListProjects; double-click to start research is off.");
    }
}
