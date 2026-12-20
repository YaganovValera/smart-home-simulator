using System.Windows.Input;
using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public class LightDeviceViewModel : DeviceViewModelBase
{
    private readonly LightDevice _device;

    public LightDeviceViewModel(LightDevice device)
        : base(device)
    {
        _device = device;
        TurnOnCommand = new RelayCommand(TurnOn);
        TurnOffCommand = new RelayCommand(TurnOff);
    }

    public bool IsOn => _device.IsOn;

    public int Brightness
    {
        get => _device.Brightness;
        set
        {
            if (_device.Brightness == value)
            {
                return;
            }

            _device.SetBrightness(value);
            OnPropertyChanged();
        }
    }

    public ICommand TurnOnCommand { get; }

    public ICommand TurnOffCommand { get; }

    private void TurnOn()
    {
        _device.TurnOn();
        OnPropertyChanged(nameof(IsOn));
    }

    private void TurnOff()
    {
        _device.TurnOff();
        OnPropertyChanged(nameof(IsOn));
    }
}
