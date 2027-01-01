using System.Windows.Input;
using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public class LightDeviceViewModel : DeviceViewModelBase, IDisposable
{
    private readonly LightDevice _device;

    public LightDeviceViewModel(LightDevice device)
        : base(device)
    {
        _device = device;
        _device.PowerStateChanged += OnPowerStateChanged;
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
            OnPropertyChanged(nameof(GlowOpacity));
            OnPropertyChanged(nameof(StatusCaption));
        }
    }

    public double GlowOpacity => IsOn ? Brightness / 100.0 : 0;

    public string StatusCaption => IsOn ? $"{Brightness}%" : "Выкл";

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
        OnPropertyChanged(nameof(GlowOpacity));
        OnPropertyChanged(nameof(StatusCaption));
    }
}
