using System;
using System.Collections.Generic;
using RimWorld;
using ResearchUnified;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace ResearchUnifiedUIRethemed;

// The active project's bar, with the project's name inside it on the left and its progress as a percentage on the right.
internal static class ActiveProject
{
    private const float BarInset = 15f;
    private const float BarTextPadding = 10f;
    private const float BarTextGap = 8f;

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

    public static bool DrawProjectProgressPrefix(Rect rect, ResearchProjectDef project, string prefixTitle, float prefixWidth)
    {
        if (!Look.On || project == null) return true;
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
            if (Event.current.type == EventType.Repaint) DrawBar(bar, project.ProgressPercent);

            ProgressText texts = TextFor(project);
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(new Rect(bar.xMax - BarTextPadding - texts.percentWidth, bar.y, texts.percentWidth, bar.height), texts.percent);

            var nameRect = new Rect(bar.x + BarTextPadding, bar.y, Mathf.Max(0f, bar.width - 2f * BarTextPadding - texts.percentWidth - BarTextGap), bar.height);
            Text.Anchor = TextAnchor.MiddleLeft;
            Text.WordWrap = true;
            Widgets.Label(nameRect, project.LabelCap);
            TooltipHandler.TipRegion(bar, texts.tip);
            return false;
        }
        catch (Exception ex)
        {
            Look.Fail(ex);
            return true;
        }
        finally
        {
            Text.Anchor = anchor;
            Text.Font = font;
            Text.WordWrap = wrap;
        }
    }

    private static void DrawBar(Rect rect, float fillPercent)
    {
        Rounded.BeginBatch();
        try
        {
            Rounded.Fill(rect, Theme.BGDark);
            float width = Mathf.Round(rect.width * Mathf.Clamp01(fillPercent));
            if (width >= 1f)
                Rounded.Fill(new Rect(rect.x, rect.y, width, rect.height), Theme.HighlightBlue,
                    width >= rect.width - Rounded.Radius ? Corners.All : Corners.TopLeft | Corners.BottomLeft);
            Rounded.Border(rect, Color.Lerp(Theme.BGDark, Theme.HighlightGray, 0.35f));
        }
        finally
        {
            Rounded.EndBatch();
        }
    }
}
