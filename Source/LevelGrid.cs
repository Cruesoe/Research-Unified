using UnityEngine;

namespace ResearchUnified;

public static class LevelGrid
{
    public const float RowHeight = 30f;
    public const float SymbolSize = 16f;
    private const float SymbolsWidth = 78f;
    private const float BoxWidth = 64f;
    private const float InnerGap = 8f;
    private const float CellGap = 18f;
    private const float RowGap = 4f;

    public static int Rows(int levels) => (levels + LevelStars.PerTier - 1) / LevelStars.PerTier;

    public static float Height(int levels) => Rows(levels) * (RowHeight + RowGap);

    public static Rect Symbols(Rect area, int index)
    {
        Rect cell = Cell(area, index);
        return new Rect(cell.x, cell.y, SymbolsWidth, cell.height);
    }

    public static Rect Box(Rect area, int index, float inset)
    {
        Rect cell = Cell(area, index);
        return new Rect(cell.x + SymbolsWidth + InnerGap, cell.y + inset, BoxWidth, cell.height - inset * 2f);
    }

    private static Rect Cell(Rect area, int index)
    {
        int row = index / LevelStars.PerTier;
        int column = index % LevelStars.PerTier;
        float width = SymbolsWidth + InnerGap + BoxWidth;
        return new Rect(area.x + column * (width + CellGap), area.y + row * (RowHeight + RowGap), width, RowHeight);
    }
}
