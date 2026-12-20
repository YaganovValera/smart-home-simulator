namespace SmartHomeSimulator.Core;

public class LightDevice : Device, ISwitchable
{
    public const int MinBrightness = 0;
    public const int MaxBrightness = 100;
    public const int DefaultBrightness = 100;

    public LightDevice(string name)
        : this(Guid.NewGuid(), name)
    {
    }

    internal LightDevice(Guid id, string name)
        : base(id, name)
    {
        IsOn = false;
        Brightness = DefaultBrightness;
    }

    public bool IsOn { get; private set; }

    public int Brightness { get; private set; }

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

    public void SetBrightness(int brightness)
    {
        if (brightness < MinBrightness || brightness > MaxBrightness)
        {
            throw new ArgumentOutOfRangeException(
                nameof(brightness),
                brightness,
                $"Яркость должна быть от {MinBrightness} до {MaxBrightness}%.");
        }

        Brightness = brightness;
    }
}
