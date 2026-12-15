using RimWorld;
using Verse;

namespace ResearchUnified;

// Finishes the Animal era projects in every game whose colony starts above that era, as Vanilla Factions Expanded - Tribals does when it's loaded.
public class GameComponent_BasicResearch : GameComponent
{
    public GameComponent_BasicResearch(Game game)
    {
    }

    public override void FinalizeInit()
    {
        if (!BasicUnlocksState.Enabled || Faction.OfPlayer.def.techLevel <= TechLevel.Animal)
            return;
        var progress = ResearchProgress.Get();
        if (progress == null)
        {
            Log.Error("[Research: Unified] Couldn't read research progress; the basic projects weren't finished.");
            return;
        }
        int finished = 0;
        foreach (ResearchProjectDef project in DefDatabase<ResearchProjectDef>.AllDefsListForReading)
        {
            if (project.techLevel == TechLevel.Animal && project.baseCost > 0f && !project.IsFinished)
            {
                progress[project] = project.Cost;
                finished++;
            }
        }
        if (finished == 0)
            return;
        Find.ResearchManager.ReapplyAllMods();
        if (BasicUnlocksState.Ready)
            BasicUnlocks.RefreshPawns();
    }
}
