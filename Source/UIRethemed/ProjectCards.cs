using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ResearchUnifiedUIRethemed;

internal static class ProjectCards
{
    private const int HoverSalt = 52947;

    private static readonly Func<MainTabWindow_Research, ResearchProjectDef, string> GetLabel =
        AccessTools.MethodDelegate<Func<MainTabWindow_Research, ResearchProjectDef, string>>(
            AccessTools.Method(typeof(MainTabWindow_Research), "GetLabel", new[] { typeof(ResearchProjectDef) }));
    private static readonly AccessTools.FieldRef<MainTabWindow_Research, ResearchProjectDef> SelectedProject =
        AccessTools.FieldRefAccess<MainTabWindow_Research, ResearchProjectDef>("selectedProject");
    private static readonly AccessTools.FieldRef<MainTabWindow_Research, QuickSearchWidget> SearchWidget =
        AccessTools.FieldRefAccess<MainTabWindow_Research, QuickSearchWidget>("quickSearchWidget");
    private static readonly AccessTools.FieldRef<MainTabWindow_Research, HashSet<ResearchProjectDef>> MatchingProjects =
        AccessTools.FieldRefAccess<MainTabWindow_Research, HashSet<ResearchProjectDef>>("matchingProjects");

    // Lifetime: one card in ListProjects, from its label lookup to its button.
    private static MainTabWindow_Research window;
    private static ResearchProjectDef project;

    // Stands in for the window's GetLabel call in ListProjects, which comes just before each card is drawn.
    public static string Label(MainTabWindow_Research owner, ResearchProjectDef card)
    {
        window = owner;
        project = card;
        return GetLabel(owner, card);
    }

    public static bool Card(ref Rect rect, string label, Color bgColor, Color textColor, Color borderColor, Color unfilledBgColor,
        bool cacheHeight, float borderSize, bool doMouseoverSound, bool active, float fillPercent)
    {
        MainTabWindow_Research owner = window;
        ResearchProjectDef card = project;
        window = null;
        project = null;
        if (!Look.On || owner == null || card == null)
            return Widgets.CustomButtonText(ref rect, label, bgColor, textColor, borderColor, unfilledBgColor, cacheHeight, borderSize, doMouseoverSound, active, fillPercent);
        if (Event.current.type == EventType.Repaint)
        {
            try
            {
                Draw(rect, owner, card, borderColor, fillPercent);
            }
            catch (Exception ex)
            {
                Look.Fail(ex);
            }
        }
        if (doMouseoverSound) MouseoverSounds.DoRegion(rect);
        return active && Widgets.ButtonInvisible(rect, doMouseoverSound: false);
    }

    private static void Draw(Rect rect, MainTabWindow_Research owner, ResearchProjectDef card, Color vanillaBorder, float progress)
    {
        bool current = Find.ResearchManager.IsCurrentProject(card);
        bool finished = card.IsFinished;
        bool locked = !current && (card.IsHidden || (!finished && !card.CanStartNow));
        bool noMatch = SearchWidget(owner).filter.Active && !MatchingProjects(owner).Contains(card);

        Color accent = finished ? Theme.HighlightGreen : locked ? Theme.HighlightGray : Theme.HighlightBlue;
        Color face = locked ? Theme.BG : Color.Lerp(Theme.BG, accent, finished ? 0.45f : 0.4f);
        Color edge = locked ? Theme.BGLight : Color.Lerp(Theme.BG, accent, current ? 1f : 0.85f);
        bool thick = current;
        if (SelectedProject(owner) == card)
        {
            edge = Theme.HighlightYellow;
            thick = true;
        }
        else if (vanillaBorder == TexUI.HighlightLineResearchColor || vanillaBorder == TexUI.DependencyOutlineResearchColor)
        {
            edge = vanillaBorder;
            thick = true;
        }

        float hover = ThemeMotion.Hover(rect, HoverSalt, Mouse.IsOver(rect));
        Rounded.BeginBatch();
        try
        {
            Rounded.Fill(rect, face);
            float width = finished ? 0f : Mathf.Round(rect.width * Mathf.Clamp01(progress));
            if (width >= 1f)
                Rounded.Fill(new Rect(rect.x, rect.y, width, rect.height), Color.Lerp(Theme.BG, Theme.HighlightBlue, current ? 0.85f : 0.6f),
                    width >= rect.width - Rounded.Radius ? Corners.All : Corners.TopLeft | Corners.BottomLeft);
            if (hover > 0f)
                Rounded.Fill(rect.ContractedBy(2f), new Color(1f, 1f, 1f, 0.06f * hover));
            Rounded.Border(rect, edge);
            if (thick)
                Rounded.Border(rect.ContractedBy(1f), Faces.Fade(edge, 0.8f));
            if (noMatch)
                Rounded.Fill(rect, Faces.Fade(Theme.BGDark, 0.6f));
        }
        finally
        {
            Rounded.EndBatch();
        }
        if (hover > 0f)
            CoreWidgets.EdgeGlow(rect, Color.Lerp(accent, Color.white, 0.3f));
    }
}
