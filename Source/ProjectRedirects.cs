using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;

namespace ResearchUnified;

// Points every reference to a replaced project, in any def of any mod, at its replacement, then removes the replaced project.
// Then removes our own projects, and those listed as removed when unused, that only other projects' prerequisites name: their dependents take their prerequisites.
public static class ProjectRedirects
{
    private const int MaxDepth = 8;
    private const string OwnPrefix = "Cruesoe_";
    private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    // Lifetime: one Apply call.
    private static readonly Dictionary<Type, List<FieldInfo>> FieldsByType = new Dictionary<Type, List<FieldInfo>>();

    public static void Apply()
    {
        MethodInfo remove = AccessTools.Method(typeof(DefDatabase<ResearchProjectDef>), "Remove");
        try
        {
            bool removed = Replace(remove);
            removed |= RemoveUnused(remove);
            // The game spread cards apart before projects were removed, so cards that shared a square with one sit off the grid
            if (removed)
                ResearchProjectDef.GenerateNonOverlappingCoordinates();
        }
        finally
        {
            FieldsByType.Clear();
        }
    }

    private static bool Replace(MethodInfo remove)
    {
        var map = new Dictionary<ResearchProjectDef, List<ResearchProjectDef>>();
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
                map[from] = new List<ResearchProjectDef> { to };
            }
        }
        return map.Count > 0 && Rewrite(map, remove);
    }

    private static bool RemoveUnused(MethodInfo remove)
    {
        var listed = new HashSet<string>();
        foreach (ReplacedProjectsDef def in DefDatabase<ReplacedProjectsDef>.AllDefsListForReading)
            listed.AddRange(def.removedWhenUnused);
        var candidates = new HashSet<ResearchProjectDef>();
        foreach (ResearchProjectDef project in DefDatabase<ResearchProjectDef>.AllDefsListForReading)
        {
            if (project.defName.StartsWith(OwnPrefix) || listed.Contains(project.defName))
                candidates.Add(project);
        }
        if (candidates.Count == 0)
            return false;

        var used = new HashSet<ResearchProjectDef>();
        var seen = new HashSet<object>(ReferenceComparer.Instance);
        foreach (Type type in GenDefDatabase.AllDefTypesWithDatabases())
        {
            foreach (Def def in GenDefDatabase.GetAllDefsInDatabaseForDef(type))
            {
                if (def is ResearchProjectDef)
                    continue;
                Visit(def, p =>
                {
                    if (candidates.Contains(p))
                        used.Add(p);
                    return null;
                }, seen, 0);
            }
        }
        candidates.ExceptWith(used);
        if (candidates.Count == 0)
            return false;

        var map = new Dictionary<ResearchProjectDef, List<ResearchProjectDef>>();
        foreach (ResearchProjectDef project in candidates)
            map[project] = Inherited(project, candidates, new HashSet<ResearchProjectDef>());
        foreach (ResearchProjectDef project in DefDatabase<ResearchProjectDef>.AllDefsListForReading)
            project.requiredByThis?.RemoveAll(candidates.Contains);
        return Rewrite(map, remove);
    }

    // The prerequisites a dependent takes from a removed project, through any removed ones it requires.
    private static List<ResearchProjectDef> Inherited(ResearchProjectDef project, HashSet<ResearchProjectDef> removed, HashSet<ResearchProjectDef> path)
    {
        var result = new List<ResearchProjectDef>();
        if (!path.Add(project))
            return result;
        foreach (List<ResearchProjectDef> list in new[] { project.prerequisites, project.hiddenPrerequisites })
        {
            if (list == null)
                continue;
            foreach (ResearchProjectDef p in list)
            {
                foreach (ResearchProjectDef q in removed.Contains(p) ? Inherited(p, removed, path) : new List<ResearchProjectDef> { p })
                {
                    if (!result.Contains(q))
                        result.Add(q);
                }
            }
        }
        return result;
    }

    private static bool Rewrite(Dictionary<ResearchProjectDef, List<ResearchProjectDef>> map, MethodInfo remove)
    {
        var seen = new HashSet<object>(ReferenceComparer.Instance);
        foreach (Type type in GenDefDatabase.AllDefTypesWithDatabases())
        {
            foreach (Def def in GenDefDatabase.GetAllDefsInDatabaseForDef(type))
            {
                if (!(def is ResearchProjectDef project && map.ContainsKey(project)))
                    Visit(def, p => map.TryGetValue(p, out List<ResearchProjectDef> to) ? to : null, seen, 0);
            }
        }
        if (remove == null)
        {
            Log.Warning("[Research: Unified] Couldn't remove replaced research projects; they stay in the tree with nothing to unlock.");
            return false;
        }
        foreach (ResearchProjectDef from in map.Keys)
            remove.Invoke(null, new object[] { from });
        return true;
    }

    // replace gives a project's replacements, or null to keep it
    private static void Visit(object obj, Func<ResearchProjectDef, List<ResearchProjectDef>> replace, HashSet<object> seen, int depth)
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
                    List<ResearchProjectDef> to = replace(project);
                    if (to != null)
                        field.SetValue(obj, to.Count > 0 ? to[0] : null);
                    break;
                case Def _:
                    break;
                case Array array when array.Rank != 1:
                    break;
                case IList list:
                    VisitList(list, replace, seen, depth + 1);
                    break;
                default:
                    if (Walkable(value.GetType()))
                        Visit(value, replace, seen, depth + 1);
                    break;
            }
        }
    }

    private static void VisitList(IList list, Func<ResearchProjectDef, List<ResearchProjectDef>> replace, HashSet<object> seen, int depth)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            object item = list[i];
            if (item is ResearchProjectDef project)
            {
                List<ResearchProjectDef> to = replace(project);
                if (to == null)
                    continue;
                if (list.IsFixedSize)
                {
                    if (to.Count > 0)
                        list[i] = to[0];
                    continue;
                }
                list.RemoveAt(i);
                for (int j = to.Count - 1; j >= 0; j--)
                {
                    if (!list.Contains(to[j]))
                        list.Insert(i, to[j]);
                }
            }
            else if (item != null && !(item is Def) && Walkable(item.GetType()))
            {
                Visit(item, replace, seen, depth);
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
