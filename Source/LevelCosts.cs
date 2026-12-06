using System.Collections.Generic;
using System.Text;
using Verse;

namespace ResearchUnified;

public static class LevelCosts
{
    // The costs the levels were given at startup. Lifetime: session.
    public static readonly List<float> Applied = new List<float>();

    // Editor state. Lifetime: session, rebuilt on reset.
    private static string[] texts;
    private static bool valid = true;
    private static bool needsRestart;

    public static ResearchLevelsDef Def => DefDatabase<ResearchLevelsDef>.GetNamedSilentFail(ResearchLevelAssigner.LevelsDefName);

    public static List<float> Current(bool warn)
    {
        List<float> usual = Def?.costs;
        string text = ResearchUnifiedMod.Settings?.levelCosts;
        if (usual == null || text.NullOrEmpty())
            return usual;
        if (TryParse(text, usual.Count, out List<float> costs))
            return costs;
        if (warn)
            Log.Warning($"[Research: Unified] The level costs in the settings ({text}) aren't valid; the usual costs are used.");
        return usual;
    }

    public static string[] Texts
    {
        get
        {
            if (texts == null)
                Build();
            return texts;
        }
    }

    public static bool Valid => valid;

    public static bool NeedsRestart
    {
        get
        {
            if (texts == null)
                Build();
            return needsRestart;
        }
    }

    public static bool AnyChanged => !ResearchUnifiedMod.Settings.levelCosts.NullOrEmpty();

    public static void Edit(int index, string text)
    {
        StringBuilder digits = new StringBuilder();
        foreach (char c in text ?? "")
        {
            if (char.IsDigit(c) && digits.Length < 7)
                digits.Append(c);
        }
        texts[index] = digits.ToString();
        List<float> usual = Def?.costs;
        List<float> costs = null;
        valid = usual != null && TryParse(string.Join(",", texts), usual.Count, out costs);
        if (!valid)
            return;
        ResearchUnifiedMod.Settings.levelCosts = Same(costs, usual) ? "" : Format(costs);
        needsRestart = Applied.Count > 0 && !Same(Applied, costs);
    }

    public static void Reset()
    {
        ResearchUnifiedMod.Settings.levelCosts = "";
        texts = null;
        valid = true;
    }

    private static void Build()
    {
        List<float> costs = Current(false) ?? new List<float>();
        texts = new string[costs.Count];
        for (int i = 0; i < costs.Count; i++)
            texts[i] = ((int)costs[i]).ToString();
        valid = true;
        needsRestart = Applied.Count > 0 && !Same(Applied, costs);
    }

    public static bool TryParse(string text, int count, out List<float> costs)
    {
        costs = new List<float>(count);
        foreach (string part in (text ?? "").Split(','))
        {
            if (!int.TryParse(part.Trim(), out int cost) || cost <= 0 || (costs.Count > 0 && cost <= costs[costs.Count - 1]))
                return false;
            costs.Add(cost);
        }
        return costs.Count == count;
    }

    public static string Format(IList<float> costs)
    {
        string[] parts = new string[costs.Count];
        for (int i = 0; i < costs.Count; i++)
            parts[i] = ((int)costs[i]).ToString();
        return string.Join(",", parts);
    }

    public static bool Same(IList<float> a, IList<float> b)
    {
        if (a == null || b == null || a.Count != b.Count)
            return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
                return false;
        }
        return true;
    }
}
