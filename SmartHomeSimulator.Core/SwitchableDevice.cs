namespace SmartHomeSimulator.Core;

public abstract class SwitchableDevice : Device, ISwitchable
{
    protected SwitchableDevice(string name)
        : base(name)
    {
    }

    internal SwitchableDevice(Guid id, string name)
        : base(id, name)
    {
    }

    public bool IsOn { get; private set; }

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
}
