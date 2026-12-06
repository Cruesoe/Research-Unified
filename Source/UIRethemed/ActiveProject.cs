using System;
using UIRethemed.Core;
using UnityEngine;

namespace ResearchUnifiedUIRethemed;

internal static class ActiveProject
{
    public static bool Bar(Rect rect, float fillPercent)
    {
        if (!Look.On) return false;
        if (Event.current.type != EventType.Repaint) return true;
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
            return true;
        }
        catch (Exception ex)
        {
            Look.Fail(ex);
            return false;
        }
    }
}
