using System.Numerics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Maths;

namespace Content.Client._Rat.Factions.UI;

/// <summary>
/// Arranges children in a fixed number of equal-width columns per row so cards
/// always share width evenly and wrap inner rich text without overflowing.
/// </summary>
public sealed class EqualColumnsContainer : Container
{
    public int Columns { get; set; } = 2;
    public float HSeparation { get; set; } = 10f;
    public float VSeparation { get; set; } = 10f;

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        var count = ChildCount;
        if (count == 0)
            return Vector2.Zero;

        var cols = Math.Max(1, Columns);
        var width = float.IsFinite(availableSize.X) && availableSize.X > 0
            ? availableSize.X
            : 900f;
        var colWidth = MathF.Max(0f, (width - HSeparation * (cols - 1)) / cols);

        var totalHeight = 0f;
        var rows = (count + cols - 1) / cols;

        for (var r = 0; r < rows; r++)
        {
            var rowHeight = 0f;
            var start = r * cols;
            var end = Math.Min(start + cols, count);

            for (var i = start; i < end; i++)
            {
                var child = GetChild(i);
                child.Measure(new Vector2(colWidth, float.PositiveInfinity));
                rowHeight = MathF.Max(rowHeight, child.DesiredSize.Y);
            }

            totalHeight += rowHeight;
            if (r > 0)
                totalHeight += VSeparation;
        }

        return new Vector2(width, totalHeight);
    }

    protected override Vector2 ArrangeOverride(Vector2 finalSize)
    {
        var count = ChildCount;
        if (count == 0)
            return finalSize;

        var cols = Math.Max(1, Columns);
        var colWidth = MathF.Max(0f, (finalSize.X - HSeparation * (cols - 1)) / cols);
        var rows = (count + cols - 1) / cols;

        var y = 0f;
        for (var r = 0; r < rows; r++)
        {
            var rowHeight = 0f;
            var start = r * cols;
            var end = Math.Min(start + cols, count);

            for (var i = start; i < end; i++)
            {
                var child = GetChild(i);
                rowHeight = MathF.Max(rowHeight, child.DesiredSize.Y);
            }

            for (var i = start; i < end; i++)
            {
                var col = i - start;
                var x = col * (colWidth + HSeparation);
                var child = GetChild(i);
                child.Arrange(UIBox2.FromDimensions(x, y, colWidth, rowHeight));
            }

            y += rowHeight + VSeparation;
        }

        return finalSize;
    }
}
