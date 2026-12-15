using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;

namespace ResearchUnified;

public static class ResearchProgress
{
    private static readonly FieldInfo Field = typeof(ResearchManager).GetField("progress", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    public static Dictionary<ResearchProjectDef, float> Get() => Field?.GetValue(Find.ResearchManager) as Dictionary<ResearchProjectDef, float>;
}
