using System;
using System.Collections.Generic;
using Verse;

namespace ResearchUnified;

// Work and designators a basic project unlocks; inert while Vanilla Factions Expanded - Tribals, which gates them itself, is loaded.
public class BasicUnlocksExtension : DefModExtension
{
    public List<WorkTypeDef> workTypes;
    public WorkTags workTags;
    public List<Type> designators;
}
