using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ResearchUnified;

// Gates work types, work tags and designators on the basic projects, as Vanilla Factions Expanded - Tribals does with its own.
[StaticConstructorOnStartup]
public static class BasicUnlocks
{
    public sealed class Entry
    {
        public ResearchProjectDef project;
        public WorkTags tags;
        public string reason;
    }

    private static readonly List<Entry> Entries = new List<Entry>();
    private static readonly Dictionary<WorkTypeDef, Entry> ByWorkType = new Dictionary<WorkTypeDef, Entry>();
    private static readonly Dictionary<Type, Entry> ByDesignator = new Dictionary<Type, Entry>();
    private static readonly Dictionary<DesignationDef, Entry> ByDesignation = new Dictionary<DesignationDef, Entry>();
    private static readonly Dictionary<ResearchProjectDef, List<Def>> Unlocks = new Dictionary<ResearchProjectDef, List<Def>>();
    private static readonly HashSet<string> Reasons = new HashSet<string>();

    static BasicUnlocks()
    {
        if (!BasicUnlocksState.Enabled)
            return;
        var designationOf = AccessTools.PropertyGetter(typeof(Designator), "Designation");
        foreach (ResearchProjectDef project in DefDatabase<ResearchProjectDef>.AllDefsListForReading)
        {
            var ext = project.GetModExtension<BasicUnlocksExtension>();
            if (ext == null)
                continue;
            var entry = new Entry { project = project, tags = ext.workTags, reason = "ResearchUnified_ResearchToUnlock".Translate(project.label) };
            Entries.Add(entry);
            Reasons.Add(entry.reason);
            var unlocks = new List<Def>();
            foreach (Type type in ext.designators ?? new List<Type>())
            {
                if (type == null || !typeof(Designator).IsAssignableFrom(type))
                {
                    Log.Error($"[Research: Unified] {project.defName} names a designator type that doesn't exist.");
                    continue;
                }
                ByDesignator[type] = entry;
                try
                {
                    var designator = (Designator)Activator.CreateInstance(type);
                    if (designationOf?.Invoke(designator, null) is DesignationDef designation)
                        ByDesignation[designation] = entry;
                    unlocks.Add(new BasicUnlockDef { defName = type.Name, label = designator.Label, description = designator.Desc, icon = designator.icon as Texture2D });
                }
                catch (Exception e)
                {
                    Log.Warning($"[Research: Unified] Couldn't read designator {type.Name} for {project.defName}: {e.Message}");
                }
            }
            foreach (WorkTypeDef workType in ext.workTypes ?? new List<WorkTypeDef>())
            {
                ByWorkType[workType] = entry;
                unlocks.Insert(0, new BasicUnlockDef { defName = workType.defName, label = "ResearchUnified_WorkTypeUnlock".Translate(workType.gerundLabel), description = workType.description });
            }
            if (unlocks.Count > 0)
                Unlocks[project] = unlocks;
        }
        BasicUnlocksState.Ready = Entries.Count > 0;
    }

    private static bool Locked(Entry entry) => Current.Game != null && !entry.project.IsFinished;

    public static bool IsBasic(ResearchProjectDef project) => Entries.Any(e => e.project == project);

    public static bool IsReason(string text) => text != null && Reasons.Contains(text);

    public static string WorkTypeReason(WorkTypeDef workType) => ByWorkType.TryGetValue(workType, out Entry e) && Locked(e) ? e.reason : null;

    public static string DesignatorReason(Type type) => ByDesignator.TryGetValue(type, out Entry e) && Locked(e) ? e.reason : null;

    public static string DesignationReason(DesignationDef def) => def != null && ByDesignation.TryGetValue(def, out Entry e) && Locked(e) ? e.reason : null;

    public static void AddLockedWorkTypes(List<WorkTypeDef> list)
    {
        foreach (KeyValuePair<WorkTypeDef, Entry> pair in ByWorkType)
        {
            if (Locked(pair.Value) && !list.Contains(pair.Key))
                list.Add(pair.Key);
        }
    }

    public static WorkTags LockedTags()
    {
        WorkTags tags = WorkTags.None;
        for (int i = 0; i < Entries.Count; i++)
        {
            if (Entries[i].tags != WorkTags.None && Locked(Entries[i]))
                tags |= Entries[i].tags;
        }
        return tags;
    }

    public static string TagReason(WorkTags tag)
    {
        for (int i = 0; i < Entries.Count; i++)
        {
            if ((Entries[i].tags & tag) != 0 && Locked(Entries[i]))
                return Entries[i].reason;
        }
        return null;
    }

    public static List<Def> UnlocksOf(ResearchProjectDef project) => Unlocks.TryGetValue(project, out List<Def> list) ? list : null;

    public static void RefreshPawns()
    {
        foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive.ToList())
            pawn.Notify_DisabledWorkTypesChanged();
    }
}
