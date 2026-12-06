using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ResearchUnified;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace ResearchUnifiedUIRethemed;

// A failing Core call logs once and falls back to the plain page for the session.
[StaticConstructorOnStartup]
public static class SettingsPage
{
    private const string Part = "ResearchUnified.Settings";

    // Open cards. Lifetime: session.
    private static readonly List<string> Open = new List<string> { "Levels" };
    private static readonly Func<float, float, float> Cards = DrawCards;
    private static readonly Action<Listing_Standard> LevelsBody = Levels;
    private static readonly Func<List<ChoiceSection>> StyleChoices = BuildStyleChoices;
    private static readonly Action DrawAction = DrawCore;

    private static SettingsCards cards;
    private static Texture2D levelsIcon;
    private static Vector2 scroll;
    private static float contentHeight;
    private static Rect drawRect;
    private static string[] controlNames;

    static SettingsPage()
    {
        try
        {
            Register();
            ResearchUnifiedMod.ThemedSettings = Draw;
        }
        catch (Exception e)
        {
            Log.Warning($"[Research: Unified] UI Rethemed settings page unavailable: {e.Message}");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Register() => SettingsWindow.UseTheme(ResearchUnifiedMod.Instance);

    private static bool Draw(Rect inRect)
    {
        try
        {
            return DrawThemed(inRect);
        }
        catch (Exception e)
        {
            Log.Warning($"[Research: Unified] UI Rethemed settings page failed, using the plain page: {e.Message}");
            ResearchUnifiedMod.ThemedSettings = null;
            return false;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool DrawThemed(Rect inRect)
    {
        if (Failsafe.Failed(Part))
            return false;
        if (cards == null)
        {
            cards = new SettingsCards("ResearchUnified", () => Open);
            levelsIcon = CoreWidgets.Icon("star");
        }
        drawRect = inRect;
        return Failsafe.Run(Part, DrawAction);
    }

    private static void DrawCore()
    {
        try
        {
            contentHeight = cards.Column(drawRect, ref scroll, contentHeight, Cards);
        }
        finally
        {
            Theme.CloseScrolls();
            Theme.Reset();
        }
        cards.Finish();
    }

    private static float DrawCards(float y, float width)
    {
        SettingsText text = ResearchUnifiedMod.Strings;
        y = cards.Card(y, width, "Levels", levelsIcon, text.levelsHeading, null, LevelsBody);
        return y;
    }

    private static void Levels(Listing_Standard listing)
    {
        SettingsText text = ResearchUnifiedMod.Strings;
        ResearchUnifiedSettings settings = ResearchUnifiedMod.Settings;
        cards.Dropdown(listing.GetRect(SettingsCards.LineHeight), text.style, text.StyleName(settings.style), levelsIcon, text.styleTip, StyleChoices);
        listing.Gap(4f);
        SettingsCards.Hint(listing, text.costsHint);
        string[] texts = LevelCosts.Texts;
        if (controlNames == null || controlNames.Length != texts.Length)
        {
            controlNames = new string[texts.Length];
            for (int i = 0; i < texts.Length; i++)
                controlNames[i] = $"ResearchUnified_Cost_{i}";
        }
        Rect grid = listing.GetRect(LevelGrid.Height(texts.Length));
        for (int i = 0; i < texts.Length; i++)
        {
            LevelStars.DrawLevel(LevelGrid.Symbols(grid, i), i + 1, LevelGrid.SymbolSize, settings.style);
            string typed = texts[i];
            SearchField.TextBox(LevelGrid.Box(grid, i, 1f), ref typed, controlNames[i], "", 7, TextAnchor.MiddleRight);
            if (typed != texts[i])
                LevelCosts.Edit(i, typed);
        }
        if (!LevelCosts.Valid)
            SettingsCards.Warning(listing, text.invalidCosts);
        listing.Gap(4f);
        bool any = LevelCosts.AnyChanged;
        if (SettingsCards.ResetButton(listing, text.resetCosts, any, text.resetCostsTip, text.nothingToReset) && any)
            cards.Later(LevelCosts.Reset);
        if (LevelCosts.NeedsRestart)
        {
            listing.Gap(4f);
            SettingsCards.Warning(listing, text.restartNeeded);
        }
    }

    private static List<ChoiceSection> BuildStyleChoices()
    {
        SettingsText text = ResearchUnifiedMod.Strings;
        ChoiceSection section = new ChoiceSection();
        foreach (LevelStyle style in Enum.GetValues(typeof(LevelStyle)))
        {
            LevelStyle chosen = style;
            section.items.Add(new ChoiceItem
            {
                label = text.StyleName(style),
                tick = true,
                on = ResearchUnifiedMod.Settings.style == style,
                action = () => ResearchUnifiedMod.Settings.style = chosen
            });
        }
        return new List<ChoiceSection> { section };
    }
}
