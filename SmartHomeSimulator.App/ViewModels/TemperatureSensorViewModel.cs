using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public class TemperatureSensorViewModel : DeviceViewModelBase
{
    private readonly TemperatureSensor _sensor;

    public TemperatureSensorViewModel(TemperatureSensor sensor)
        : base(sensor)
    {
        _sensor = sensor;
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
}
