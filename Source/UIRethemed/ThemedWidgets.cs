using System;
using System.Collections.Generic;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ResearchUnifiedUIRethemed;

internal static class ThemedWidgets
{
    private const float TabGap = 4f;
    private const float TabHeight = 28f;
    // Vanilla's overflow tab rows: 32px for one row, 31px a row for more.
    private const float TabRowStep = 31f;

    private static string stopResearchLabel;

    public static void MenuSection(Rect rect)
    {
        if (!Look.On)
        {
            Widgets.DrawMenuSection(rect);
            return;
        }
        if (Event.current.type != EventType.Repaint) return;
        try
        {
            Rounded.BeginBatch();
            try
            {
                Rounded.Fill(rect, Theme.BGLight);
                Rounded.Border(rect, Theme.WindowOutline);
            }
            finally
            {
                Rounded.EndBatch();
            }
        }
        catch (Exception ex)
        {
            Look.Fail(ex);
        }
    }

    public static TabRecord TabsOverflow<T>(Rect baseRect, List<T> tabs, float minTabWidth, float maxTabWidth) where T : TabRecord
    {
        if (!Look.On) return TabDrawer.DrawTabsOverflow(baseRect, tabs, minTabWidth, maxTabWidth);
        TabRecord picked = null;
        Failsafe.Watch();
        try
        {
            picked = DrawTabs(baseRect, tabs, minTabWidth, maxTabWidth);
        }
        catch (Exception ex)
        {
            Look.Caught(ex);
        }
        Failsafe.Unwatch(Look.Part);
        return picked;
    }

    private static TabRecord DrawTabs<T>(Rect baseRect, List<T> tabs, float minTabWidth, float maxTabWidth) where T : TabRecord
    {
        int count = tabs.Count;
        if (count == 0) return null;
        int rows = Mathf.Max(1, Mathf.CeilToInt(count * minTabWidth / baseRect.width));
        int perRow = Mathf.CeilToInt(count / (float)rows);
        TabRecord picked = null;
        for (int row = 0, first = 0; row < rows && first < count; row++, first += perRow)
        {
            int inRow = Mathf.Min(perRow, count - first);
            float width = Mathf.Min(rows > 1 ? float.MaxValue : maxTabWidth, (baseRect.width - TabGap * (perRow - 1)) / perRow);
            float y = baseRect.y + row * TabRowStep;
            for (int i = 0; i < inRow; i++)
            {
                T tab = tabs[first + i];
                var rect = new Rect(Mathf.Round(baseRect.x + i * (width + TabGap)), y, Mathf.Floor(width), TabHeight);
                bool selected = tab.Selected;
                if (!tab.TutorTag.NullOrEmpty()) UIHighlighter.HighlightOpportunity(rect, tab.TutorTag);
                MouseoverSounds.DoRegion(rect, SoundDefOf.Mouseover_Tab);
                bool clicked = CoreWidgets.Button(rect, tab.label, on: selected);
                // Vanilla greys the tabs with no search matches.
                if (tab.labelColor.HasValue && !selected && Event.current.type == EventType.Repaint)
                    Rounded.Fill(rect, Faces.Fade(Theme.BG, 0.55f));
                if (Mouse.IsOver(rect))
                {
                    string tip = tab.GetTip();
                    if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(rect, tip);
                }
                if (clicked && !selected)
                {
                    picked = tab;
                    Action action = tab.clickedAction;
                    if (action != null) Failsafe.Later(action);
                }
            }
        }
        return picked;
    }

    public static void CardHoverHighlight(Rect rect)
    {
        if (!Look.On) Widgets.DrawLightHighlight(rect);
    }

    public static void SearchMatchHighlight(Rect rect, Color? color)
    {
        if (!Look.On)
        {
            Widgets.DrawStrongHighlight(rect, color);
            return;
        }
        if (Event.current.type != EventType.Repaint) return;
        try
        {
            Rounded.Fill(rect, Faces.Fade(Theme.TitleAccent, 0.45f));
        }
        catch (Exception ex)
        {
            Look.Fail(ex);
        }
    }

    public static bool StartButton(Rect rect, string label, bool drawBackground, bool doMouseoverSound, bool active, TextAnchor? overrideTextAnchor)
    {
        if (!Look.On) return Widgets.ButtonText(rect, label, drawBackground, doMouseoverSound, active, overrideTextAnchor);
        stopResearchLabel ??= "StopResearch".Translate().Resolve();
        bool clicked = false;
        Failsafe.Watch();
        try
        {
            Color accent = label == stopResearchLabel ? Theme.HighlightRed : Theme.HighlightGreen;
            if (doMouseoverSound) MouseoverSounds.DoRegion(rect);
            clicked = CoreWidgets.Button(rect, label, accent: accent, enabled: active, raised: true);
        }
        catch (Exception ex)
        {
            Look.Caught(ex);
        }
        Failsafe.Unwatch(Look.Part);
        return clicked;
    }

    public static void LockedHighlight(Rect rect)
    {
        if (!Look.On)
        {
            Widgets.DrawHighlight(rect);
            return;
        }
        if (Event.current.type != EventType.Repaint) return;
        try
        {
            Faces.Well(rect, Theme.HighlightGray);
        }
        catch (Exception ex)
        {
            Look.Fail(ex);
        }
    }

    public static Rect ProgressBar(Rect rect, float fillPercent, Texture2D fillTex, Texture2D bgTex, bool doBorder)
    {
        if (!Look.On) return Widgets.FillableBar(rect, fillPercent, fillTex, bgTex, doBorder);
        if (Event.current.type != EventType.Repaint) return rect;
        try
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
        catch (Exception ex)
        {
            Look.Fail(ex);
        }
        return rect;
    }
}
