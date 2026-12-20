namespace SmartHomeSimulator.Core;

public class TemperatureSensor : Device
{
    public const double MinTemperature = -20;
    public const double MaxTemperature = 50;
    public const double DefaultTemperature = 22.0;

    public TemperatureSensor(string name)
        : this(Guid.NewGuid(), name)
    {
    }

    internal TemperatureSensor(Guid id, string name)
        : base(id, name)
    {
        Temperature = DefaultTemperature;
    }

    public double Temperature { get; private set; }

    public event EventHandler<SensorReadingChangedEventArgs<double>>? TemperatureChanged;

    public void SetTemperature(double temperature)
    {
        if (double.IsNaN(temperature)
            || double.IsInfinity(temperature)
            || temperature < MinTemperature
            || temperature > MaxTemperature)
        {
            throw new ArgumentOutOfRangeException(
                nameof(temperature),
                temperature,
                $"Температура должна быть конечным числом от {MinTemperature} до {MaxTemperature} °C.");
        }

        if (temperature == Temperature)
        {
            return;
        }

        var previousValue = Temperature;
        Temperature = temperature;
        TemperatureChanged?.Invoke(
            this,
            new SensorReadingChangedEventArgs<double>(previousValue, temperature, DateTimeOffset.UtcNow));
    }
}
