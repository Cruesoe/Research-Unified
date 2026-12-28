using Verse;

namespace ResearchUnified;

// Read from patch Prepare methods in the Mod constructor, so this class has no static constructor of its own.
public static class BasicUnlocksState
{
    public static readonly bool Enabled = !ModsConfig.IsActive("OskarPotocki.VFE.Tribals");

    public static bool Ready;
}
