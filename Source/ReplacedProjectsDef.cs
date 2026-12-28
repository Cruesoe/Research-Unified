using System.Collections.Generic;
using Verse;

namespace ResearchUnified;

public class ReplacedProjectsDef : Def
{
    public List<ProjectReplacement> replacements = new List<ProjectReplacement>();

    // defNames removed, like our own projects, when only other projects' prerequisites name them.
    public List<string> removedWhenUnused = new List<string>();
}
