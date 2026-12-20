using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public abstract class DeviceViewModelBase : ViewModelBase
{
    protected DeviceViewModelBase(Device device)
    {
        Device = device;
    }

    protected Device Device { get; }

    public string Name => Device.Name;
}
