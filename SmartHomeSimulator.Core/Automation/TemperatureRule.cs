namespace SmartHomeSimulator.Core.Automation;

public class TemperatureRule : AutomationRule
{
    private readonly TemperatureSensor _sensor;

    public TemperatureRule(
        string name,
        TemperatureSensor source,
        double threshold,
        TemperatureComparison comparison,
        ISwitchable target,
        AutomationAction action)
        : this(Guid.NewGuid(), name, source, threshold, comparison, target, action)
    {
    }

    internal TemperatureRule(
        Guid id,
        string name,
        TemperatureSensor source,
        double threshold,
        TemperatureComparison comparison,
        ISwitchable target,
        AutomationAction action)
        : base(id, name, source, target, action)
    {
        if (double.IsNaN(threshold)
            || double.IsInfinity(threshold)
            || threshold < TemperatureSensor.MinTemperature
            || threshold > TemperatureSensor.MaxTemperature)
        {
            throw new ArgumentOutOfRangeException(
                nameof(threshold),
                threshold,
                $"Порог должен быть конечным числом от {TemperatureSensor.MinTemperature} до {TemperatureSensor.MaxTemperature} °C.");
        }

        if (!Enum.IsDefined(comparison))
        {
            throw new ArgumentOutOfRangeException(nameof(comparison), comparison, "Неизвестное сравнение температуры.");
        }

        _sensor = source;
        Threshold = threshold;
        Comparison = comparison;
    }

    public double Threshold { get; }

    public TemperatureComparison Comparison { get; }

    protected override void AttachHandlers()
    {
        _sensor.TemperatureChanged += OnTemperatureChanged;
    }

    protected override void DetachHandlers()
    {
        _sensor.TemperatureChanged -= OnTemperatureChanged;
    }

    private void OnTemperatureChanged(object? sender, SensorReadingChangedEventArgs<double> args)
    {
        if (!IsThresholdCrossed(args.PreviousValue, args.CurrentValue))
        {
            return;
        }

        ExecuteAction();
    }

    private bool IsThresholdCrossed(double previousValue, double currentValue)
    {
        return Comparison switch
        {
            TemperatureComparison.GreaterThan => previousValue <= Threshold && currentValue > Threshold,
            TemperatureComparison.LessThan => previousValue >= Threshold && currentValue < Threshold,
            _ => false
        };
    }
}
