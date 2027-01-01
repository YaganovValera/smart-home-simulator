namespace SmartHomeSimulator.Core;

public class LightDevice : SwitchableDevice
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
        Brightness = DefaultBrightness;
    }

    public int Brightness { get; private set; }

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
