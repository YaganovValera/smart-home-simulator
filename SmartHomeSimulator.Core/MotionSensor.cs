namespace SmartHomeSimulator.Core;

public class MotionSensor : Device
{
    public MotionSensor(string name)
        : base(name)
    {
        IsMotionDetected = false;
    }

    public bool IsMotionDetected { get; private set; }

    public event EventHandler<SensorReadingChangedEventArgs<bool>>? MotionChanged;

    public void SetMotionDetected(bool detected)
    {
        if (detected == IsMotionDetected)
        {
            return;
        }

        var previousValue = IsMotionDetected;
        IsMotionDetected = detected;
        MotionChanged?.Invoke(
            this,
            new SensorReadingChangedEventArgs<bool>(previousValue, detected, DateTimeOffset.UtcNow));
    }
}
