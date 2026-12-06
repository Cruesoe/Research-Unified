using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using UIRethemed.Core;
using Verse;

namespace ResearchUnifiedUIRethemed;

internal static class Patches
{
    private const string LogPrefix = "[Research: Unified] ";

    private static readonly Type Window = typeof(MainTabWindow_Research);
    private static readonly MethodInfo DrawMenuSection = AccessTools.Method(typeof(Widgets), nameof(Widgets.DrawMenuSection), new[] { typeof(Rect) });
    private static readonly MethodInfo DrawTabsOverflow = AccessTools.Method(typeof(TabDrawer), nameof(TabDrawer.DrawTabsOverflow));
    private static readonly MethodInfo CustomButtonText = AccessTools.Method(typeof(Widgets), nameof(Widgets.CustomButtonText));
    private static readonly MethodInfo DrawLightHighlight = AccessTools.Method(typeof(Widgets), nameof(Widgets.DrawLightHighlight), new[] { typeof(Rect) });
    private static readonly MethodInfo DrawStrongHighlight = AccessTools.Method(typeof(Widgets), nameof(Widgets.DrawStrongHighlight), new[] { typeof(Rect), typeof(Color?) });
    private static readonly MethodInfo DrawHighlight = AccessTools.Method(typeof(Widgets), nameof(Widgets.DrawHighlight), new[] { typeof(Rect) });
    private static readonly MethodInfo FillableBar = AccessTools.Method(typeof(Widgets), nameof(Widgets.FillableBar),
        new[] { typeof(Rect), typeof(float), typeof(Texture2D), typeof(Texture2D), typeof(bool) });
    private static readonly MethodInfo ButtonText = AccessTools.Method(typeof(Widgets), nameof(Widgets.ButtonText),
        new[] { typeof(Rect), typeof(string), typeof(bool), typeof(bool), typeof(bool), typeof(TextAnchor?) });
    private static readonly MethodInfo GetLabel = AccessTools.Method(Window, "GetLabel", new[] { typeof(ResearchProjectDef) });

    public static void Apply(Harmony harmony)
    {
        Failsafe.Label(Look.Part, "ResearchUnified_WindowPart");
        Patch(harmony, Window, "ListProjects", transpiler: nameof(ListProjectsTranspiler));
        Patch(harmony, typeof(Verse.Window), "get_Margin", postfix: nameof(WindowChrome.MarginPostfix), owner: typeof(WindowChrome));
        Patch(harmony, typeof(Verse.Window), "InnerWindowOnGUI", prefix: nameof(WindowChrome.InnerWindowOnGUIPrefix), owner: typeof(WindowChrome));
        Patch(harmony, Window, "get_InitialSize", postfix: nameof(WindowChrome.InitialSizePostfix), owner: typeof(WindowChrome));
        Patch(harmony, Window, nameof(MainTabWindow_Research.PostOpen), postfix: nameof(WindowChrome.PostOpenPostfix), owner: typeof(WindowChrome));
        Patch(harmony, Window, nameof(MainTabWindow_Research.DoWindowContents), prefix: nameof(WindowChrome.DoWindowContentsPrefix),
            finalizer: nameof(WindowChrome.DoWindowContentsFinalizer), owner: typeof(WindowChrome));
        Patch(harmony, Window, "DrawRightRect", transpiler: nameof(DrawRightRectTranspiler));
        Patch(harmony, Window, "DrawProjectInfo", transpiler: nameof(DrawProjectInfoTranspiler));
        Patch(harmony, Window, "DrawStartButton", transpiler: nameof(DrawStartButtonTranspiler));
        Patch(harmony, Window, "DrawProjectProgress", transpiler: nameof(DrawProjectProgressTranspiler));
    }

    private static void Patch(Harmony harmony, Type type, string method, string prefix = null, string postfix = null,
        string transpiler = null, string finalizer = null, Type owner = null)
    {
        MethodInfo target = AccessTools.DeclaredMethod(type, method) ?? AccessTools.Method(type, method);
        if (target == null)
        {
            Log.Warning($"{LogPrefix}{type.Name}.{method} not found; that part of the window stays vanilla.");
            return;
        }
        HarmonyMethod Hook(Type declaring, string name) => name == null ? null : new HarmonyMethod(AccessTools.Method(declaring, name));
        Type hooks = owner ?? typeof(Patches);
        harmony.Patch(target, Hook(hooks, prefix), Hook(hooks, postfix), Hook(typeof(Patches), transpiler), Hook(hooks, finalizer));
    }

    private static IEnumerable<CodeInstruction> DrawRightRectTranspiler(IEnumerable<CodeInstruction> instructions) =>
        Redirect(instructions, "DrawRightRect",
            (DrawMenuSection, Stand(typeof(ThemedWidgets), nameof(ThemedWidgets.MenuSection))),
            (DrawTabsOverflow, Stand(typeof(ThemedWidgets), nameof(ThemedWidgets.TabsOverflow))));

    private static IEnumerable<CodeInstruction> DrawProjectInfoTranspiler(IEnumerable<CodeInstruction> instructions) =>
        Redirect(instructions, "DrawProjectInfo", (DrawMenuSection, Stand(typeof(ThemedWidgets), nameof(ThemedWidgets.MenuSection))));

    private static IEnumerable<CodeInstruction> DrawStartButtonTranspiler(IEnumerable<CodeInstruction> instructions) =>
        Redirect(instructions, "DrawStartButton",
            (ButtonText, Stand(typeof(ThemedWidgets), nameof(ThemedWidgets.StartButton))),
            (DrawHighlight, Stand(typeof(ThemedWidgets), nameof(ThemedWidgets.LockedHighlight))));

    private static IEnumerable<CodeInstruction> DrawProjectProgressTranspiler(IEnumerable<CodeInstruction> instructions) =>
        Redirect(instructions, "DrawProjectProgress", (FillableBar, Stand(typeof(ThemedWidgets), nameof(ThemedWidgets.ProgressBar))));

    private static IEnumerable<CodeInstruction> ListProjectsTranspiler(IEnumerable<CodeInstruction> instructions) =>
        Redirect(instructions, "ListProjects",
            (GetLabel, Stand(typeof(ProjectCards), nameof(ProjectCards.Label))),
            (CustomButtonText, Stand(typeof(ProjectCards), nameof(ProjectCards.Card))),
            (DrawLightHighlight, Stand(typeof(ThemedWidgets), nameof(ThemedWidgets.CardHoverHighlight))),
            (DrawStrongHighlight, Stand(typeof(ThemedWidgets), nameof(ThemedWidgets.SearchMatchHighlight))));

    private static MethodInfo Stand(Type type, string name) => AccessTools.Method(type, name);

    private static IEnumerable<CodeInstruction> Redirect(IEnumerable<CodeInstruction> instructions, string where, params (MethodInfo target, MethodInfo replacement)[] calls)
    {
        var found = new bool[calls.Length];
        foreach (CodeInstruction instruction in instructions)
        {
            if ((instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) && instruction.operand is MethodInfo called)
            {
                for (int i = 0; i < calls.Length; i++)
                {
                    MethodInfo target = calls[i].target;
                    if (target == null) continue;
                    MethodInfo replacement = calls[i].replacement;
                    if (called.IsGenericMethod && target.IsGenericMethodDefinition && called.GetGenericMethodDefinition() == target)
                    {
                        instruction.operand = replacement.MakeGenericMethod(called.GetGenericArguments());
                        found[i] = true;
                        break;
                    }
                    if (called == target)
                    {
                        instruction.operand = replacement;
                        found[i] = true;
                        break;
                    }
                }
            }
            yield return instruction;
        }
        for (int i = 0; i < calls.Length; i++)
            if (!found[i]) Log.Warning($"{LogPrefix}{calls[i].replacement.Name} found no call to replace in {where}; that part stays vanilla.");
    }
}
