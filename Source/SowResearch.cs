using Verse;

namespace ResearchUnified;

// The game assumes a grower's default plant (potatoes) needs no research, so sowing never checks it.
public static class SowResearch
{
    public static ResearchProjectDef FirstMissing(ThingDef plant)
    {
        var needed = plant?.plant?.sowResearchPrerequisites;
        if (needed == null)
            return null;
        for (int i = 0; i < needed.Count; i++)
        {
            if (!needed[i].IsFinished)
                return needed[i];
        }
        return null;
    }
}
