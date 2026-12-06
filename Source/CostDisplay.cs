using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ResearchUnified;

// Stands in for the research cost wherever the game shows it, for projects with a level.
public static class CostDisplay
{
    public const float NodeSymbolSize = 13f;

    // The last progress text built. Lifetime: session.
    private static ResearchProjectDef percentProject;
    private static float percentValue = -1f;
    private static string percentText;

    public static void CostLabel(Rect rect, string label, ResearchProjectDef project)
    {
        if (!LevelStars.Draw(rect, project, NodeSymbolSize))
            Widgets.Label(rect, label);
    }

    public static string ProgressLabel(string label, ResearchProjectDef project) =>
        LevelStars.HidesCost(project) ? Percent(project) : label;

    public static string Percent(ResearchProjectDef project)
    {
        float percent = project.ProgressPercent;
        if (project != percentProject || percent != percentValue)
        {
            percentProject = project;
            percentValue = percent;
            percentText = percent.ToStringPercent();
        }
        return percentText;
    }

    // Loads the original's parameter named argument before the call at index, and points that call at replacement
    public static bool RedirectCall(List<CodeInstruction> list, int index, MethodBase original, string argument, MethodInfo replacement)
    {
        int position = -1;
        ParameterInfo[] parameters = original.GetParameters();
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].Name == argument)
                position = i + (original.IsStatic ? 0 : 1);
        }
        if (position < 0)
            return false;
        CodeInstruction load = CodeInstruction.LoadArgument(position);
        load.labels.AddRange(list[index].labels);
        list[index].labels.Clear();
        list.Insert(index, load);
        list[index + 1].opcode = System.Reflection.Emit.OpCodes.Call;
        list[index + 1].operand = replacement;
        return true;
    }
}
