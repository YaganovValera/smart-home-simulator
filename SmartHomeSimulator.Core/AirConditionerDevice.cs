namespace SmartHomeSimulator.Core;

public class AirConditionerDevice : Device, ISwitchable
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
        IsOn = false;
        TargetTemperature = DefaultTargetTemperature;
    }

    public bool IsOn { get; private set; }

    public int TargetTemperature { get; private set; }

    public event EventHandler? PowerStateChanged;

    public void TurnOn()
    {
        if (IsOn)
        {
            return;
        }

        IsOn = true;
        PowerStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void TurnOff()
    {
        if (!IsOn)
        {
            return;
        }

        IsOn = false;
        PowerStateChanged?.Invoke(this, EventArgs.Empty);
    }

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
