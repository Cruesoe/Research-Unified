using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ResearchUnified;

// The active project's bar holds the project's name on its left and its progress as a percentage on its right.
// Windows built on the research window keep vanilla's layout, with the percentage in place of the points when a level hides the cost.
[HarmonyPatch(typeof(MainTabWindow_Research), "DrawProjectProgress")]
public static class Patch_MainTabWindow_Research_DrawProjectProgress
{
    private const float BarInset = 15f;
    private const float BarTextPadding = 10f;
    private const float BarTextGap = 8f;

    // Set by the UI Rethemed add-on; draws the bar and returns true, or returns false for vanilla's bar.
    public static Func<Rect, float, bool> ThemedBar;

    private static Texture2D fillTex;
    private static Texture2D bgTex;
    // Research: Organized draws this bar itself.
    private static bool off = ModsConfig.IsActive("cruesoe.research.organized");

    // Rebuilt when a project's progress, cost or level display changes. Lifetime: session.
    private static readonly Dictionary<ResearchProjectDef, ProgressText> progressTexts = new Dictionary<ResearchProjectDef, ProgressText>();

    private sealed class ProgressText
    {
        public float progress = -1f;
        public float cost = -1f;
        public bool hidesCost;
        public string percent;
        public float percentWidth;
        public string tip;
    }

    // Text.Font must already be the font the percentage is drawn in.
    private static ProgressText TextFor(ResearchProjectDef project)
    {
        if (!progressTexts.TryGetValue(project, out ProgressText text)) progressTexts[project] = text = new ProgressText();
        float progress = project.ProgressApparent;
        float cost = project.CostApparent;
        bool hidesCost = LevelStars.HidesCost(project);
        if (text.progress != progress || text.cost != cost || text.hidesCost != hidesCost)
        {
            text.progress = progress;
            text.cost = cost;
            text.hidesCost = hidesCost;
            text.percent = Mathf.FloorToInt(project.ProgressPercent * 100f) + "%";
            text.percentWidth = Text.CalcSize(text.percent).x;
            text.tip = project.LabelCap + "\n" + (hidesCost ? text.percent : project.ProgressApparentString + " / " + cost.ToString("F0"));
        }
        return text;
    }

    public static bool Prefix(MainTabWindow_Research __instance, Rect rect, ResearchProjectDef project, string prefixTitle, float prefixWidth)
    {
        if (off || project == null || __instance.GetType() != typeof(MainTabWindow_Research)) return true;
        TextAnchor anchor = Text.Anchor;
        GameFont font = Text.Font;
        bool wrap = Text.WordWrap;
        try
        {
            Text.Font = GameFont.Small;
            Rect bar = rect;
            if (!string.IsNullOrEmpty(prefixTitle))
            {
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(rect.x, rect.y, prefixWidth, rect.height), prefixTitle + ":");
                bar.xMin = rect.x + prefixWidth + 10f;
            }
            bar = bar.ContractedBy(BarInset);
            DrawBar(bar, project.ProgressPercent);

            ProgressText texts = TextFor(project);
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(new Rect(bar.xMax - BarTextPadding - texts.percentWidth, bar.y, texts.percentWidth, bar.height), texts.percent);

            Rect nameRect = new Rect(bar.x + BarTextPadding, bar.y, Mathf.Max(0f, bar.width - 2f * BarTextPadding - texts.percentWidth - BarTextGap), bar.height);
            Text.Anchor = TextAnchor.MiddleLeft;
            Text.WordWrap = true;
            Widgets.Label(nameRect, project.LabelCap);
            TooltipHandler.TipRegion(bar, texts.tip);
            return false;
        }
        catch (Exception ex)
        {
            off = true;
            Log.Error($"[Research: Unified] The active project's bar failed; it is drawn as vanilla's for this session: {ex}");
            return true;
        }
        finally
        {
            Text.Anchor = anchor;
            Text.Font = font;
            Text.WordWrap = wrap;
        }
    }

    private static void DrawBar(Rect bar, float fillPercent)
    {
        if (ThemedBar != null && ThemedBar(bar, fillPercent)) return;
        fillTex ??= (Texture2D)AccessTools.Field(typeof(MainTabWindow_Research), "ResearchBarFillTex").GetValue(null);
        bgTex ??= (Texture2D)AccessTools.Field(typeof(MainTabWindow_Research), "ResearchBarBGTex").GetValue(null);
        Widgets.FillableBar(bar, fillPercent, fillTex, bgTex, doBorder: true);
    }

    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        List<CodeInstruction> list = new List<CodeInstruction>(instructions);
        MethodInfo cost = AccessTools.PropertyGetter(typeof(ResearchProjectDef), nameof(ResearchProjectDef.CostApparent));
        MethodInfo filter = AccessTools.Method(typeof(CostDisplay), nameof(CostDisplay.ProgressLabel));
        int projectArgument = -1;
        ParameterInfo[] parameters = original.GetParameters();
        for (int p = 0; p < parameters.Length; p++)
        {
            if (parameters[p].Name == "project")
                projectArgument = p + (original.IsStatic ? 0 : 1);
        }
        bool seenCost = false;
        for (int i = 0; i < list.Count && projectArgument >= 0; i++)
        {
            if (list[i].Calls(cost))
                seenCost = true;
            else if (seenCost && list[i].operand is MethodInfo method && method.DeclaringType == typeof(string) && method.Name == nameof(string.Concat))
            {
                list.Insert(i + 1, CodeInstruction.LoadArgument(projectArgument));
                list.Insert(i + 2, new CodeInstruction(System.Reflection.Emit.OpCodes.Call, filter));
                return list;
            }
        }
        Log.Warning("[Research: Unified] Couldn't find the points on the active project's bar; it shows them.");
        return list;
    }
}
