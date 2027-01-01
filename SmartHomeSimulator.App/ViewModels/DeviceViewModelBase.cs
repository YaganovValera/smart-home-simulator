using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public abstract class DeviceViewModelBase : ViewModelBase
{
    protected DeviceViewModelBase(Device device)
    {
        Device = device;
    }

    protected internal Device Device { get; }

    public Guid Id => Device.Id;

    public string Name => Device.Name;

    private bool _isSelected;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
            {
                return;
            }

            _isSelected = value;
            OnPropertyChanged();
        }
    }

    internal void Rename(string name)
    {
        Device.Rename(name);
        OnPropertyChanged(nameof(Name));
    }
}
