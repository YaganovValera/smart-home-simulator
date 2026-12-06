namespace SmartHomeSimulator.Core;

public class LightDevice : Device
{
    public const int MinBrightness = 0;
    public const int MaxBrightness = 100;
    public const int DefaultBrightness = 100;

    public LightDevice(string name)
        : base(name)
    {
        IsOn = false;
        Brightness = DefaultBrightness;
    }

    public bool IsOn { get; private set; }

    public int Brightness { get; private set; }

    public void TurnOn()
    {
        IsOn = true;
    }

    public void TurnOff()
    {
        IsOn = false;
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
