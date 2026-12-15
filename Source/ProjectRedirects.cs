using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;

namespace ResearchUnified;

// Points every reference to a replaced project, in any def of any mod, at its replacement, then removes the replaced project.
public static class ProjectRedirects
{
    private const int MaxDepth = 8;
    private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    // Lifetime: one Apply call.
    private static readonly Dictionary<Type, List<FieldInfo>> FieldsByType = new Dictionary<Type, List<FieldInfo>>();

    public static void Apply()
    {
        var map = new Dictionary<ResearchProjectDef, ResearchProjectDef>();
        foreach (ReplacedProjectsDef def in DefDatabase<ReplacedProjectsDef>.AllDefsListForReading)
        {
            foreach (ProjectReplacement replacement in def.replacements)
            {
                ResearchProjectDef from = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(replacement.from);
                if (from == null)
                    continue;
                ResearchProjectDef to = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(replacement.to);
                if (to == null)
                {
                    Log.Warning($"[Research: Unified] {replacement.to} is missing, so {replacement.from} wasn't replaced.");
                    continue;
                }
                map[from] = to;
            }
        }
        if (map.Count == 0)
            return;

        var seen = new HashSet<object>(ReferenceComparer.Instance);
        try
        {
            foreach (Type type in GenDefDatabase.AllDefTypesWithDatabases())
            {
                foreach (Def def in GenDefDatabase.GetAllDefsInDatabaseForDef(type))
                {
                    if (!(def is ResearchProjectDef project && map.ContainsKey(project)))
                        Visit(def, map, seen, 0);
                }
            }
        }
        finally
        {
            FieldsByType.Clear();
        }

        MethodInfo remove = AccessTools.Method(typeof(DefDatabase<ResearchProjectDef>), "Remove");
        if (remove == null)
        {
            Log.Warning("[Research: Unified] Couldn't remove replaced research projects; they stay in the tree with nothing to unlock.");
            return;
        }
        foreach (ResearchProjectDef from in map.Keys)
            remove.Invoke(null, new object[] { from });
        // The game spread cards apart before the replaced projects were removed, so cards that shared a square with one sit off the grid
        ResearchProjectDef.GenerateNonOverlappingCoordinates();
    }

    private static void Visit(object obj, Dictionary<ResearchProjectDef, ResearchProjectDef> map, HashSet<object> seen, int depth)
    {
        if (depth > MaxDepth || !seen.Add(obj))
            return;
        foreach (FieldInfo field in Fields(obj.GetType()))
        {
            object value = field.GetValue(obj);
            switch (value)
            {
                case null:
                    break;
                case ResearchProjectDef project:
                    if (map.TryGetValue(project, out ResearchProjectDef to))
                        field.SetValue(obj, to);
                    break;
                case Def _:
                    break;
                case Array array when array.Rank != 1:
                    break;
                case IList list:
                    VisitList(list, map, seen, depth + 1);
                    break;
                default:
                    if (Walkable(value.GetType()))
                        Visit(value, map, seen, depth + 1);
                    break;
            }
        }
    }

    private static void VisitList(IList list, Dictionary<ResearchProjectDef, ResearchProjectDef> map, HashSet<object> seen, int depth)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            object item = list[i];
            if (item is ResearchProjectDef project)
            {
                if (!map.TryGetValue(project, out ResearchProjectDef to))
                    continue;
                if (list.Contains(to) && !list.IsFixedSize)
                    list.RemoveAt(i);
                else
                    list[i] = to;
            }
            else if (item != null && !(item is Def) && Walkable(item.GetType()))
            {
                Visit(item, map, seen, depth);
            }
        }
    }

    private static List<FieldInfo> Fields(Type type)
    {
        if (FieldsByType.TryGetValue(type, out List<FieldInfo> fields))
            return fields;
        fields = new List<FieldInfo>();
        for (Type t = type; t != null && t != typeof(object); t = t.BaseType)
        {
            foreach (FieldInfo field in t.GetFields(InstanceFields))
            {
                Type ft = field.FieldType;
                if (field.IsInitOnly && !typeof(IList).IsAssignableFrom(ft))
                    continue;
                if (ft.IsValueType || ft == typeof(string) || typeof(Delegate).IsAssignableFrom(ft))
                    continue;
                if (typeof(Def).IsAssignableFrom(ft) && !ft.IsAssignableFrom(typeof(ResearchProjectDef)))
                    continue;
                if (!typeof(IList).IsAssignableFrom(ft) && ft != typeof(object) && !ft.IsInterface && !ft.IsAbstract && !typeof(Def).IsAssignableFrom(ft) && !Walkable(ft))
                    continue;
                fields.Add(field);
            }
        }
        FieldsByType[type] = fields;
        return fields;
    }

    // Game and mod classes; not engine, .NET or Unity objects
    private static bool Walkable(Type type)
    {
        if (type.IsValueType || type == typeof(string) || typeof(Delegate).IsAssignableFrom(type) || typeof(Type).IsAssignableFrom(type))
            return false;
        string ns = type.Namespace ?? "";
        return !ns.StartsWith("System") && !ns.StartsWith("UnityEngine") && !ns.StartsWith("Unity.") && !ns.StartsWith("Microsoft");
    }

    private sealed class ReferenceComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceComparer Instance = new ReferenceComparer();
        public new bool Equals(object a, object b) => ReferenceEquals(a, b);
        public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
    }
}
