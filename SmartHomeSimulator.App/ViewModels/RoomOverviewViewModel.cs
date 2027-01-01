using System.Collections.ObjectModel;
using System.ComponentModel;
using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public sealed class RoomOverviewViewModel : ViewModelBase, IDisposable
{
    private readonly Room _room;
    private bool _isSelected;
    private double _lightOpacity;

    public RoomOverviewViewModel(Room room, IEnumerable<DeviceViewModelBase> devices)
    {
        _room = room;
        _room.PropertyChanged += OnRoomPropertyChanged;
        Devices = new ObservableCollection<DeviceViewModelBase>(devices);
        TemperatureSensors = [];
        foreach (var device in Devices)
        {
            device.PropertyChanged += OnDevicePropertyChanged;
            if (device is TemperatureSensorViewModel temperature)
            {
                TemperatureSensors.Add(temperature);
            }
        }

        RefreshLighting();
    }

    public Room Room => _room;

    public Guid Id => _room.Id;

    public string Name => _room.Name;

    public ObservableCollection<DeviceViewModelBase> Devices { get; }

    public ObservableCollection<TemperatureSensorViewModel> TemperatureSensors { get; }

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

    public double LightOpacity
    {
        get => _lightOpacity;
        private set
        {
            if (_lightOpacity.Equals(value))
            {
                return;
            }

            _lightOpacity = value;
            OnPropertyChanged();
        }
    }

    public void Dispose()
    {
        _room.PropertyChanged -= OnRoomPropertyChanged;
        foreach (var device in Devices)
        {
            device.PropertyChanged -= OnDevicePropertyChanged;
        }
    }

    private void OnRoomPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Room.Name))
        {
            OnPropertyChanged(nameof(Name));
        }
    }

    private void OnDevicePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LightDeviceViewModel.IsOn) or nameof(LightDeviceViewModel.Brightness))
        {
            RefreshLighting();
        }
    }

    private void RefreshLighting()
    {
        var brightness = Devices.OfType<LightDeviceViewModel>()
            .Where(light => light.IsOn)
            .Select(light => light.Brightness)
            .DefaultIfEmpty(0)
            .Max();
        LightOpacity = brightness / 100.0;
    }
}
