using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace ResearchUnified;

public class ResearchUnifiedMod : Mod
{
    public static ResearchUnifiedSettings Settings;
    public static ResearchUnifiedMod Instance;

    // Set by the UI Rethemed add-on; returns false to draw the plain page.
    public static Func<Rect, bool> ThemedSettings;

    private static SettingsText text;

    private static readonly Listing_Standard Listing = new Listing_Standard();

    public static SettingsText Strings => text ??= new SettingsText();

    public ResearchUnifiedMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<ResearchUnifiedSettings>();
        new Harmony("cruesoe.research.unified").PatchAll(typeof(ResearchUnifiedMod).Assembly);
    }

    public override string SettingsCategory() => "Research: Unified";

    public override void DoSettingsWindowContents(Rect inRect)
    {
        if (ThemedSettings != null && ThemedSettings(inRect))
            return;
        SettingsText strings = Strings;
        Listing_Standard listing = Listing;
        listing.Begin(inRect);
        listing.Label(strings.levelsHeading);
        Rect styleLine = listing.GetRect(30f);
        Widgets.Label(styleLine.LeftPart(0.4f), strings.style);
        Rect button = new Rect(styleLine.x + styleLine.width * 0.4f, styleLine.y, Mathf.Min(280f, styleLine.width * 0.6f), styleLine.height);
        if (Widgets.ButtonText(button, strings.StyleName(Settings.style)))
            Find.WindowStack.Add(new FloatMenu(StyleOptions()));
        TooltipHandler.TipRegion(button, strings.styleTip);
        listing.Gap(6f);
        listing.Label(strings.costsHint);
        listing.Gap(4f);
        string[] texts = LevelCosts.Texts;
        Rect grid = listing.GetRect(LevelGrid.Height(texts.Length));
        for (int i = 0; i < texts.Length; i++)
        {
            LevelStars.DrawLevel(LevelGrid.Symbols(grid, i), i + 1, LevelGrid.SymbolSize, Settings.style);
            string typed = Widgets.TextField(LevelGrid.Box(grid, i, 2f), texts[i]);
            if (typed != texts[i])
                LevelCosts.Edit(i, typed);
        }
        if (!LevelCosts.Valid)
        {
            GUI.color = ColorLibrary.RedReadable;
            listing.Label(strings.invalidCosts);
            GUI.color = Color.white;
        }
        listing.Gap(6f);
        Rect reset = listing.GetRect(30f);
        reset.width = Mathf.Min(reset.width, 200f);
        bool any = LevelCosts.AnyChanged;
        if (Widgets.ButtonText(reset, strings.resetCosts, active: any) && any)
            LevelCosts.Reset();
        TooltipHandler.TipRegion(reset, any ? strings.resetCostsTip : strings.nothingToReset);
        if (LevelCosts.NeedsRestart)
        {
            GUI.color = ColorLibrary.Yellow;
            listing.Label(strings.restartNeeded);
            GUI.color = Color.white;
        }
        listing.End();
    }

    private static List<FloatMenuOption> StyleOptions()
    {
        List<FloatMenuOption> options = new List<FloatMenuOption>();
        foreach (LevelStyle style in Enum.GetValues(typeof(LevelStyle)))
        {
            LevelStyle chosen = style;
            options.Add(new FloatMenuOption(Strings.StyleName(style), () => Settings.style = chosen));
        }
        return options;
    }
}
