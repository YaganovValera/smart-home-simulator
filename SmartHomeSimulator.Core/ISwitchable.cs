namespace SmartHomeSimulator.Core;

public interface ISwitchable
{
    bool IsOn { get; }

    void TurnOn();

    void TurnOff();

    event EventHandler? PowerStateChanged;
}
