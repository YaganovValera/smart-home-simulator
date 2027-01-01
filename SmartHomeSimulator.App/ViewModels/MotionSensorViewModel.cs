using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public class MotionSensorViewModel : DeviceViewModelBase
{
    private readonly MotionSensor _sensor;

    public MotionSensorViewModel(MotionSensor sensor)
        : base(sensor)
    {
        _sensor = sensor;
    }

    public bool IsMotionDetected
    {
        get => _sensor.IsMotionDetected;
        set
        {
            if (_sensor.IsMotionDetected == value)
            {
                return;
            }

            _sensor.SetMotionDetected(value);
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusCaption));
        }
    }

    public string StatusCaption => IsMotionDetected ? "Движение" : "Тихо";
}
