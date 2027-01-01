using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace SmartHomeSimulator.App.Views;

public sealed class RoomLayoutPanel : Panel
{
    private const double Gap = 6;
    private const double MarginSize = 4;
    private const double MinFurnitureWidth = 64;
    private const double FurnitureAspect = 110.0 / 160.0;

    public static readonly DependencyProperty FurnitureIndexProperty = DependencyProperty.Register(
        nameof(FurnitureIndex),
        typeof(int),
        typeof(RoomLayoutPanel),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsArrange));

    private ItemsControl? _devices;
    private bool _listening;

    public int FurnitureIndex
    {
        get => (int)GetValue(FurnitureIndexProperty);
        set => SetValue(FurnitureIndexProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        EnsureDeviceListener();
        var furniture = GetFurnitureHost();
        var devices = GetDevicesControl();
        furniture?.Measure(availableSize);
        devices?.Measure(availableSize);

        var width = double.IsInfinity(availableSize.Width) ? 220 : availableSize.Width;
        var height = double.IsInfinity(availableSize.Height) ? 140 : availableSize.Height;
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        EnsureDeviceListener();
        var furniture = GetFurnitureHost();
        var devicesControl = GetDevicesControl();
        if (devicesControl is null)
        {
            furniture?.Arrange(new Rect(finalSize));
            return finalSize;
        }

        devicesControl.Measure(finalSize);
        var deviceElements = GetDeviceElements(devicesControl);
        foreach (var device in deviceElements)
        {
            device.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        }

        var placements = PlaceDevices(deviceElements, finalSize);
        for (var i = 0; i < deviceElements.Count; i++)
        {
            Canvas.SetLeft(deviceElements[i], placements[i].X);
            Canvas.SetTop(deviceElements[i], placements[i].Y);
        }

        devicesControl.Arrange(new Rect(finalSize));

        if (furniture is not null)
        {
            ApplyFurnitureSelection(furniture);
            if (TryGetFurnitureRect(finalSize, placements, out var furnitureRect))
            {
                furniture.Visibility = Visibility.Visible;
                furniture.Arrange(furnitureRect);
            }
            else
            {
                furniture.Visibility = Visibility.Collapsed;
                furniture.Arrange(new Rect());
            }
        }

        return finalSize;
    }

    private void EnsureDeviceListener()
    {
        var devices = GetDevicesControl();
        if (devices is null || _listening && ReferenceEquals(_devices, devices))
        {
            return;
        }

        if (_devices is not null)
        {
            _devices.ItemContainerGenerator.StatusChanged -= OnContainersChanged;
        }

        _devices = devices;
        _devices.ItemContainerGenerator.StatusChanged += OnContainersChanged;
        _listening = true;
    }

    private void OnContainersChanged(object? sender, EventArgs e)
    {
        if (_devices?.ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
        {
            InvalidateArrange();
        }
    }

    private FrameworkElement? GetFurnitureHost()
    {
        return InternalChildren.Count > 0 ? InternalChildren[0] as FrameworkElement : null;
    }

    private ItemsControl? GetDevicesControl()
    {
        return InternalChildren.OfType<ItemsControl>().FirstOrDefault();
    }

    private static List<FrameworkElement> GetDeviceElements(ItemsControl itemsControl)
    {
        var elements = new List<FrameworkElement>();
        for (var i = 0; i < itemsControl.Items.Count; i++)
        {
            if (itemsControl.ItemContainerGenerator.ContainerFromIndex(i) is FrameworkElement element)
            {
                elements.Add(element);
            }
        }

        return elements;
    }

    private void ApplyFurnitureSelection(FrameworkElement furniture)
    {
        if (furniture is not Panel host)
        {
            return;
        }

        for (var i = 0; i < host.Children.Count; i++)
        {
            host.Children[i].Visibility = i == FurnitureIndex ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private static Rect[] PlaceDevices(IReadOnlyList<FrameworkElement> devices, Size room)
    {
        if (devices.Count == 0)
        {
            return [];
        }

        var cornerPlacements = PlaceInCorners(devices, room);
        if (FitsWithoutOverlap(cornerPlacements, room))
        {
            return cornerPlacements;
        }

        return PlaceCompact(devices, room);
    }

    private static Rect[] PlaceInCorners(IReadOnlyList<FrameworkElement> devices, Size room)
    {
        var placements = new Rect[devices.Count];
        var offsets = new double[4];
        for (var i = 0; i < devices.Count; i++)
        {
            var size = devices[i].DesiredSize;
            var corner = i % 4;
            var stack = offsets[corner];
            placements[i] = corner switch
            {
                0 => new Rect(MarginSize, MarginSize + stack, size.Width, size.Height),
                1 => new Rect(room.Width - size.Width - MarginSize, MarginSize + stack, size.Width, size.Height),
                2 => new Rect(
                    room.Width - size.Width - MarginSize,
                    room.Height - size.Height - MarginSize - stack,
                    size.Width,
                    size.Height),
                _ => new Rect(MarginSize, room.Height - size.Height - MarginSize - stack, size.Width, size.Height)
            };
            offsets[corner] += size.Height + Gap;
        }

        return placements;
    }

    private static Rect[] PlaceCompact(IReadOnlyList<FrameworkElement> devices, Size room)
    {
        var placements = new Rect[devices.Count];
        var x = MarginSize;
        var y = MarginSize;
        var rowHeight = 0.0;
        for (var i = 0; i < devices.Count; i++)
        {
            var size = devices[i].DesiredSize;
            if (x > MarginSize && x + size.Width > room.Width - MarginSize)
            {
                x = MarginSize;
                y += rowHeight + Gap;
                rowHeight = 0;
            }

            placements[i] = new Rect(x, y, size.Width, size.Height);
            x += size.Width + Gap;
            rowHeight = Math.Max(rowHeight, size.Height);
        }

        return placements;
    }

    private static bool FitsWithoutOverlap(IReadOnlyList<Rect> placements, Size room)
    {
        for (var i = 0; i < placements.Count; i++)
        {
            var rect = placements[i];
            if (rect.X < 0 || rect.Y < 0 || rect.Right > room.Width + 0.5 || rect.Bottom > room.Height + 0.5)
            {
                return false;
            }

            for (var j = i + 1; j < placements.Count; j++)
            {
                if (rect.IntersectsWith(Inflate(placements[j], Gap / 2)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool TryGetFurnitureRect(Size room, IReadOnlyList<Rect> devices, out Rect furnitureRect)
    {
        furnitureRect = Rect.Empty;
        var central = GetCentralSpace(room, devices);
        var maxWidth = Math.Min(room.Width * 0.58, central.Width);
        var maxHeight = Math.Min(room.Height * 0.58, central.Height);
        maxWidth = Math.Min(maxWidth, maxHeight / FurnitureAspect);
        maxHeight = maxWidth * FurnitureAspect;
        if (maxWidth < MinFurnitureWidth)
        {
            return false;
        }

        if (TryCreateFurnitureRect(room, devices, maxWidth, out furnitureRect))
        {
            return true;
        }

        var low = MinFurnitureWidth;
        var high = maxWidth;
        var found = false;
        for (var i = 0; i < 12; i++)
        {
            var mid = (low + high) / 2;
            if (TryCreateFurnitureRect(room, devices, mid, out var candidate))
            {
                furnitureRect = candidate;
                found = true;
                low = mid;
            }
            else
            {
                high = mid;
            }
        }

        return found;
    }

    private static bool TryCreateFurnitureRect(
        Size room,
        IReadOnlyList<Rect> devices,
        double width,
        out Rect furnitureRect)
    {
        var height = width * FurnitureAspect;
        var rect = new Rect((room.Width - width) / 2, (room.Height - height) / 2, width, height);
        furnitureRect = rect;
        return width >= MinFurnitureWidth
            && devices.All(device => !rect.IntersectsWith(Inflate(device, Gap)));
    }

    private static Size GetCentralSpace(Size room, IReadOnlyList<Rect> devices)
    {
        var left = MarginSize;
        var right = room.Width - MarginSize;
        var top = MarginSize;
        var bottom = room.Height - MarginSize;
        var midX = room.Width / 2;
        var midY = room.Height / 2;
        foreach (var device in devices)
        {
            var occupied = Inflate(device, Gap);
            var centerX = device.X + device.Width / 2;
            var centerY = device.Y + device.Height / 2;
            if (centerX <= midX)
            {
                left = Math.Max(left, occupied.Right);
            }
            else
            {
                right = Math.Min(right, occupied.Left);
            }

            if (centerY <= midY)
            {
                top = Math.Max(top, occupied.Bottom);
            }
            else
            {
                bottom = Math.Min(bottom, occupied.Top);
            }
        }

        return new Size(Math.Max(0, right - left), Math.Max(0, bottom - top));
    }

    private static Rect Inflate(Rect rect, double amount)
    {
        return new Rect(rect.X - amount, rect.Y - amount, rect.Width + amount * 2, rect.Height + amount * 2);
    }
}
