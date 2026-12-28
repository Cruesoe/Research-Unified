using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ResearchUnified;

// On load, marks research finished at its old cost as finished at its new cost.
public class GameComponent_ResearchCostFixUp : GameComponent
{
    // Progress within this of the old cost counts as finished
    private const float Tolerance = 0.5f;

    // Each project's cost at the last save, by defName
    private Dictionary<string, float> savedCosts = new Dictionary<string, float>();

    public GameComponent_ResearchCostFixUp(Game game)
    {
    }

    public override void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            // Entries for projects whose mod isn't loaded are kept
            foreach (ResearchProjectDef proj in ResearchLevelAssigner.OriginalCosts.Keys)
            {
                savedCosts[proj.defName] = proj.baseCost;
            }
        }
        Scribe_Collections.Look(ref savedCosts, "savedCosts", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit && savedCosts == null)
        {
            savedCosts = new Dictionary<string, float>();
        }
    }

    public override void LoadedGame()
    {
        if (!(ResearchProgress.Get() is Dictionary<ResearchProjectDef, float> progress))
        {
            Log.Error("[Research: Unified] Couldn't read research progress; finished research in this save wasn't checked.");
            return;
        }
        int fixedCount = 0;
        foreach (KeyValuePair<ResearchProjectDef, float> original in ResearchLevelAssigner.OriginalCosts)
        {
            ResearchProjectDef proj = original.Key;
            if (proj.baseCost <= 0f || !progress.TryGetValue(proj, out float done) || done <= 0f || done >= proj.baseCost)
            {
                continue;
            }
            // The cost at the last save, or the cost before this mod changed it
            float oldCost = savedCosts.TryGetValue(proj.defName, out float saved) ? saved : original.Value;
            if (WasFinished(done, oldCost))
            {
                progress[proj] = proj.baseCost;
                fixedCount++;
            }
        }
        if (fixedCount > 0)
        {
            Find.ResearchManager.ReapplyAllMods();
            Log.Message($"[Research: Unified] {fixedCount} research projects finished at their old cost are finished at their new cost.");
        }
    }

    private static bool WasFinished(float done, float oldCost)
    {
        return oldCost > 0f && (done >= oldCost || Math.Abs(done - oldCost) <= Tolerance);
    }
}
