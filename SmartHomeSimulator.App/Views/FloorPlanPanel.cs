using System.Windows;
using System.Windows.Controls;

namespace SmartHomeSimulator.App.Views;

public sealed class FloorPlanPanel : Panel
{
    private const double MinRoomWidth = 156;
    private const double MinRoomHeight = 128;

    protected override Size MeasureOverride(Size availableSize)
    {
        var layout = GetLayoutSize(InternalChildren.Count, availableSize);
        var rooms = GetRoomRects(InternalChildren.Count, layout);
        for (var i = 0; i < InternalChildren.Count; i++)
        {
            InternalChildren[i].Measure(rooms[i].Size);
        }

        return layout;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var layout = GetLayoutSize(InternalChildren.Count, finalSize);
        if (layout.Width < finalSize.Width || layout.Height < finalSize.Height)
        {
            layout = new Size(
                Math.Max(layout.Width, finalSize.Width),
                Math.Max(layout.Height, finalSize.Height));
        }

        var rooms = GetRoomRects(InternalChildren.Count, layout);
        for (var i = 0; i < InternalChildren.Count; i++)
        {
            InternalChildren[i].Arrange(rooms[i]);
        }

        return new Size(
            Math.Min(layout.Width, Math.Max(finalSize.Width, 0)),
            Math.Min(layout.Height, Math.Max(finalSize.Height, 0)));
    }

    private static Size GetLayoutSize(int count, Size availableSize)
    {
        var required = GetRequiredSize(count);
        var width = double.IsInfinity(availableSize.Width) || availableSize.Width <= 0
            ? required.Width
            : availableSize.Width;
        var height = double.IsInfinity(availableSize.Height) || availableSize.Height <= 0
            ? required.Height
            : availableSize.Height;

        if (width < required.Width)
        {
            width = required.Width;
        }

        if (height < required.Height)
        {
            height = required.Height;
        }

        return new Size(width, height);
    }

    private static Size GetRequiredSize(int count)
    {
        if (count <= 0)
        {
            return new Size(0, 0);
        }

        if (count == 1)
        {
            return new Size(MinRoomWidth, MinRoomHeight);
        }

        if (count == 3)
        {
            return new Size(MinRoomWidth / 0.56, MinRoomHeight * 2);
        }

        var columns = count == 2 ? 2 : count <= 4 ? 2 : 3;
        var rows = (int)Math.Ceiling(count / (double)columns);
        return new Size(columns * MinRoomWidth, rows * MinRoomHeight);
    }

    private static Rect[] GetRoomRects(int count, Size size)
    {
        if (count <= 0)
        {
            return [];
        }

        var width = Math.Max(size.Width, 1);
        var height = Math.Max(size.Height, 1);
        if (count == 1)
        {
            return [new Rect(0, 0, width, height)];
        }

        if (count == 3)
        {
            var leftWidth = Math.Round(width * 0.56);
            var rightWidth = width - leftWidth;
            var halfHeight = height / 2;
            return
            [
                new Rect(0, 0, leftWidth, height),
                new Rect(leftWidth, 0, rightWidth, halfHeight),
                new Rect(leftWidth, halfHeight, rightWidth, height - halfHeight)
            ];
        }

        var columns = count == 2 ? 2 : count <= 4 ? 2 : 3;
        var rows = (int)Math.Ceiling(count / (double)columns);
        var rects = new Rect[count];
        var rowHeight = height / rows;
        for (var row = 0; row < rows; row++)
        {
            var first = row * columns;
            var itemsInRow = Math.Min(columns, count - first);
            var roomWidth = width / itemsInRow;
            for (var column = 0; column < itemsInRow; column++)
            {
                var index = first + column;
                var x = column * roomWidth;
                var y = row * rowHeight;
                var cellWidth = column == itemsInRow - 1 ? width - x : roomWidth;
                var cellHeight = row == rows - 1 ? height - y : rowHeight;
                rects[index] = new Rect(x, y, cellWidth, cellHeight);
            }
        }

        return rects;
    }
}
