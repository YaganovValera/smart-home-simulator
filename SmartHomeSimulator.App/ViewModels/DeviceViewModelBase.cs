using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public abstract class DeviceViewModelBase : ViewModelBase
{
    protected DeviceViewModelBase(Device device)
    {
        Device = device;
    }

    protected internal Device Device { get; }

    public string Name => Device.Name;

    internal void Rename(string name)
    {
        Device.Rename(name);
        OnPropertyChanged(nameof(Name));
    }
}
