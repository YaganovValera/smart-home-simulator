using System.Windows.Input;
using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public class AirConditionerDeviceViewModel : DeviceViewModelBase, IDisposable
{
    private readonly AirConditionerDevice _device;

    public AirConditionerDeviceViewModel(AirConditionerDevice device)
        : base(device)
    {
        _device = device;
        _device.PowerStateChanged += OnPowerStateChanged;
        TurnOnCommand = new RelayCommand(TurnOn);
        TurnOffCommand = new RelayCommand(TurnOff);
    }

    public bool IsOn => _device.IsOn;

    public string StatusCaption => IsOn ? $"{TargetTemperature} °C" : "Выкл";

    public int TargetTemperature
    {
        get => _device.TargetTemperature;
        set
        {
            if (_device.TargetTemperature == value)
            {
                return;
            }

            _device.SetTargetTemperature(value);
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusCaption));
        }
    }

    public ICommand TurnOnCommand { get; }

    public ICommand TurnOffCommand { get; }

    public void Dispose()
    {
        _device.PowerStateChanged -= OnPowerStateChanged;
    }

    private void TurnOn()
    {
        _device.TurnOn();
    }

    private void TurnOff()
    {
        _device.TurnOff();
    }

    private void OnPowerStateChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(IsOn));
        OnPropertyChanged(nameof(StatusCaption));
    }
}
