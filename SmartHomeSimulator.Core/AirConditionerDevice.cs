namespace SmartHomeSimulator.Core;

public class AirConditionerDevice : SwitchableDevice
{
    public const int MinTargetTemperature = 16;
    public const int MaxTargetTemperature = 30;
    public const int DefaultTargetTemperature = 23;

    public AirConditionerDevice(string name)
        : this(Guid.NewGuid(), name)
    {
    }

    internal AirConditionerDevice(Guid id, string name)
        : base(id, name)
    {
        TargetTemperature = DefaultTargetTemperature;
    }

    public int TargetTemperature { get; private set; }

    public void SetTargetTemperature(int temperature)
    {
        if (temperature < MinTargetTemperature || temperature > MaxTargetTemperature)
        {
            throw new ArgumentOutOfRangeException(
                nameof(temperature),
                temperature,
                $"Целевая температура должна быть от {MinTargetTemperature} до {MaxTargetTemperature} °C.");
        }

        TargetTemperature = temperature;
    }
}
