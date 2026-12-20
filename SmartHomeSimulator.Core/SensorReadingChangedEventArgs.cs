namespace SmartHomeSimulator.Core;

public class SensorReadingChangedEventArgs<T> : EventArgs
{
    public SensorReadingChangedEventArgs(T previousValue, T currentValue, DateTimeOffset occurredAtUtc)
    {
        PreviousValue = previousValue;
        CurrentValue = currentValue;
        OccurredAtUtc = occurredAtUtc;
    }

    public T PreviousValue { get; }

    public T CurrentValue { get; }

    public DateTimeOffset OccurredAtUtc { get; }
}
