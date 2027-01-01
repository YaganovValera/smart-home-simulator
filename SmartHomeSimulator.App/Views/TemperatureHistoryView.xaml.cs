using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using SmartHomeSimulator.App.ViewModels;

namespace SmartHomeSimulator.App.Views;

public partial class TemperatureHistoryView : UserControl
{
    private TemperatureSensorViewModel? _sensor;

    public TemperatureHistoryView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => Attach(DataContext as TemperatureSensorViewModel);
        Unloaded += (_, _) => Attach(null);
        SizeChanged += (_, _) => Redraw();
        PlotCanvas.SizeChanged += (_, _) => Redraw();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Attach(e.NewValue as TemperatureSensorViewModel);
    }

    private void Attach(TemperatureSensorViewModel? sensor)
    {
        if (ReferenceEquals(_sensor, sensor))
        {
            Redraw();
            return;
        }

        if (_sensor is not null)
        {
            _sensor.History.CollectionChanged -= OnHistoryChanged;
        }

        _sensor = sensor;
        if (_sensor is not null)
        {
            _sensor.History.CollectionChanged += OnHistoryChanged;
        }

        Redraw();
    }

    private void OnHistoryChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Redraw();
    }

    private void Redraw()
    {
        ScaleCanvas.Children.Clear();
        PlotCanvas.Children.Clear();
        if (_sensor is null || _sensor.History.Count == 0)
        {
            return;
        }

        var width = PlotCanvas.ActualWidth;
        var height = PlotCanvas.ActualHeight;
        if (width <= 1 || height <= 1)
        {
            return;
        }

        var values = _sensor.History.Select(reading => reading.Temperature).ToArray();
        var dataMin = values.Min();
        var dataMax = values.Max();
        double scaleMin;
        double scaleMax;
        if (Math.Abs(dataMax - dataMin) < 0.05)
        {
            scaleMin = dataMin - 2;
            scaleMax = dataMax + 2;
        }
        else
        {
            var padding = Math.Max(0.5, (dataMax - dataMin) * 0.15);
            scaleMin = dataMin - padding;
            scaleMax = dataMax + padding;
        }

        var scaleRange = Math.Max(0.1, scaleMax - scaleMin);
        AddScaleLabel(scaleMax, 0);
        AddScaleLabel((scaleMin + scaleMax) / 2, height / 2 - 7);
        AddScaleLabel(scaleMin, height - 14);

        var gridBrush = (Brush)FindResource("BorderBrush");
        for (var i = 0; i < 3; i++)
        {
            var y = i * (height - 1) / 2;
            PlotCanvas.Children.Add(new Line
            {
                X1 = 0,
                X2 = width,
                Y1 = y,
                Y2 = y,
                Stroke = gridBrush,
                StrokeThickness = 1
            });
        }

        var points = new PointCollection();
        for (var i = 0; i < values.Length; i++)
        {
            var x = values.Length == 1 ? width / 2 : i * (width - 1) / (values.Length - 1);
            var y = (scaleMax - values[i]) / scaleRange * (height - 1);
            points.Add(new Point(x, y));
        }

        var accent = (Brush)FindResource("AccentBrush");
        if (points.Count > 1)
        {
            PlotCanvas.Children.Add(new Polyline
            {
                Points = points,
                Stroke = accent,
                StrokeThickness = 2,
                StrokeLineJoin = PenLineJoin.Round
            });
        }

        foreach (var point in points)
        {
            var marker = new Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = accent
            };
            Canvas.SetLeft(marker, point.X - 3);
            Canvas.SetTop(marker, point.Y - 3);
            PlotCanvas.Children.Add(marker);
        }
    }

    private void AddScaleLabel(double value, double top)
    {
        var label = new TextBlock
        {
            Text = $"{value:0.#}°",
            FontSize = 10,
            Foreground = (Brush)FindResource("MutedBrush")
        };
        Canvas.SetLeft(label, 0);
        Canvas.SetTop(label, Math.Max(0, top));
        ScaleCanvas.Children.Add(label);
    }
}
