using System.Collections.ObjectModel;
using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public class TemperatureSensorViewModel : DeviceViewModelBase, IDisposable
{
    private const int MaxHistoryCount = 30;

    private readonly TemperatureSensor _sensor;

    public TemperatureSensorViewModel(TemperatureSensor sensor)
        : base(sensor)
    {
        _sensor = sensor;
        History = [];
        _sensor.TemperatureChanged += OnTemperatureChanged;
        AddReading(DateTimeOffset.UtcNow, _sensor.Temperature);
    }

    public double Temperature
    {
        get => _sensor.Temperature;
        set
        {
            if (_sensor.Temperature == value)
            {
                return;
            }

            _sensor.SetTemperature(value);
            OnPropertyChanged();
        }
    }

    public ObservableCollection<TemperatureReading> History { get; }

    public double HistoryMinimum => History.Min(reading => reading.Temperature);

    public double HistoryAverage => History.Average(reading => reading.Temperature);

    public double HistoryMaximum => History.Max(reading => reading.Temperature);

    public void Dispose()
    {
        _sensor.TemperatureChanged -= OnTemperatureChanged;
    }

    private void OnTemperatureChanged(object? sender, SensorReadingChangedEventArgs<double> args)
    {
        AddReading(args.OccurredAtUtc, args.CurrentValue);
        OnPropertyChanged(nameof(Temperature));
    }

    private void AddReading(DateTimeOffset measuredAt, double temperature)
    {
        History.Add(new TemperatureReading(measuredAt, temperature));
        while (History.Count > MaxHistoryCount)
        {
            History.RemoveAt(0);
        }

        OnPropertyChanged(nameof(HistoryMinimum));
        OnPropertyChanged(nameof(HistoryAverage));
        OnPropertyChanged(nameof(HistoryMaximum));
    }
}
