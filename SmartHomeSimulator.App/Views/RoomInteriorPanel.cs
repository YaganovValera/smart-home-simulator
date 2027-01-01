using System.Windows;
using System.Windows.Controls;
using SmartHomeSimulator.App.ViewModels;

namespace SmartHomeSimulator.App.Views;

public sealed class RoomInteriorPanel : Panel
{
    private double _markerWidth = 78;
    private double _markerHeight = 70;

    protected override Size MeasureOverride(Size availableSize)
    {
        UpdateMarkerSize(availableSize);
        var markerSize = new Size(_markerWidth, _markerHeight);
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(markerSize);
        }

        var width = double.IsInfinity(availableSize.Width) ? 220 : availableSize.Width;
        var height = double.IsInfinity(availableSize.Height) ? 140 : availableSize.Height;
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        UpdateMarkerSize(finalSize);
        var lights = new List<UIElement>();
        var airs = new List<UIElement>();
        var temperatures = new List<UIElement>();
        var motions = new List<UIElement>();
        var others = new List<UIElement>();

        foreach (UIElement child in InternalChildren)
        {
            switch ((child as FrameworkElement)?.DataContext)
            {
                case LightDeviceViewModel:
                    lights.Add(child);
                    break;
                case AirConditionerDeviceViewModel:
                    airs.Add(child);
                    break;
                case TemperatureSensorViewModel:
                    temperatures.Add(child);
                    break;
                case MotionSensorViewModel:
                    motions.Add(child);
                    break;
                default:
                    others.Add(child);
                    break;
            }
        }

        var compact = finalSize.Height < 230 || finalSize.Width < 250;
        if (compact)
        {
            ArrangeTopRight(lights, finalSize, 2);
            ArrangeBottomRight(motions, finalSize, 2);
            ArrangeTopLeft(temperatures, finalSize, 2);
        }
        else
        {
            ArrangeRow(lights, finalSize, 4);
            ArrangeBottom(motions, finalSize, 4);
            ArrangeColumn(temperatures, finalSize, 4);
        }

        ArrangeColumnRight(airs, finalSize, 2);
        ArrangeRow(others, finalSize, Math.Max(8, finalSize.Height / 2 - _markerHeight / 2));
        return finalSize;
    }

    private void UpdateMarkerSize(Size size)
    {
        var tight = (!double.IsInfinity(size.Height) && size.Height < 124)
                    || (!double.IsInfinity(size.Width) && size.Width < 168);
        _markerWidth = tight ? 64 : 78;
        _markerHeight = tight ? 48 : 70;
    }

    private void ArrangeRow(IReadOnlyList<UIElement> children, Size size, double top)
    {
        if (children.Count == 0)
        {
            return;
        }

        var totalWidth = children.Count * _markerWidth;
        var left = Math.Max(4, (size.Width - totalWidth) / 2);
        for (var i = 0; i < children.Count; i++)
        {
            children[i].Arrange(new Rect(left + i * _markerWidth, top, _markerWidth, _markerHeight));
        }
    }

    private void ArrangeTopRight(IReadOnlyList<UIElement> children, Size size, double margin)
    {
        if (children.Count == 0)
        {
            return;
        }

        var totalWidth = children.Count * _markerWidth;
        var left = Math.Max(margin, size.Width - totalWidth - margin);
        for (var i = 0; i < children.Count; i++)
        {
            children[i].Arrange(new Rect(left + i * _markerWidth, margin, _markerWidth, _markerHeight));
        }
    }

    private void ArrangeTopLeft(IReadOnlyList<UIElement> children, Size size, double margin)
    {
        for (var i = 0; i < children.Count; i++)
        {
            children[i].Arrange(new Rect(margin, margin + i * _markerHeight, _markerWidth, _markerHeight));
        }
    }

    private void ArrangeColumn(IReadOnlyList<UIElement> children, Size size, double left)
    {
        var top = Math.Max(4, (size.Height - children.Count * _markerHeight) / 2);
        for (var i = 0; i < children.Count; i++)
        {
            children[i].Arrange(new Rect(left, top + i * _markerHeight, _markerWidth, _markerHeight));
        }
    }

    private void ArrangeColumnRight(IReadOnlyList<UIElement> children, Size size, double margin)
    {
        var left = Math.Max(margin, size.Width - _markerWidth - margin);
        var top = Math.Max(4, (size.Height - children.Count * _markerHeight) / 2);
        for (var i = 0; i < children.Count; i++)
        {
            children[i].Arrange(new Rect(left, top + i * _markerHeight, _markerWidth, _markerHeight));
        }
    }

    private void ArrangeBottom(IReadOnlyList<UIElement> children, Size size, double margin)
    {
        if (children.Count == 0)
        {
            return;
        }

        var totalWidth = children.Count * _markerWidth;
        var left = Math.Max(margin, (size.Width - totalWidth) / 2);
        var top = Math.Max(margin, size.Height - _markerHeight - margin);
        for (var i = 0; i < children.Count; i++)
        {
            children[i].Arrange(new Rect(left + i * _markerWidth, top, _markerWidth, _markerHeight));
        }
    }

    private void ArrangeBottomRight(IReadOnlyList<UIElement> children, Size size, double margin)
    {
        if (children.Count == 0)
        {
            return;
        }

        var totalWidth = children.Count * _markerWidth;
        var left = Math.Max(margin, size.Width - totalWidth - margin);
        var top = Math.Max(margin, size.Height - _markerHeight - margin);
        for (var i = 0; i < children.Count; i++)
        {
            children[i].Arrange(new Rect(left + i * _markerWidth, top, _markerWidth, _markerHeight));
        }
    }
}
