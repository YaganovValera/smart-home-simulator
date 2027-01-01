using System.Collections.ObjectModel;
using System.ComponentModel;
using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public sealed class RoomOverviewViewModel : ViewModelBase, IDisposable
{
    private readonly Room _room;
    private readonly List<LightDeviceViewModel> _lights;
    private bool _isSelected;
    private double _lightOpacity;

    public RoomOverviewViewModel(Room room, IEnumerable<DeviceViewModelBase> devices)
    {
        _room = room;
        _room.PropertyChanged += OnRoomPropertyChanged;
        Devices = new ObservableCollection<DeviceViewModelBase>(devices);
        TemperatureSensors = [];
        _lights = [];
        FurnitureIndex = ResolveFurnitureIndex(_room.Id);
        foreach (var device in Devices)
        {
            device.PropertyChanged += OnDevicePropertyChanged;
            if (device is TemperatureSensorViewModel temperature)
            {
                TemperatureSensors.Add(temperature);
            }

            if (device is LightDeviceViewModel light)
            {
                _lights.Add(light);
            }
        }

        RefreshLighting();
    }

    public Room Room => _room;

    public Guid Id => _room.Id;

    public string Name => _room.Name;

    public int FurnitureIndex { get; }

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
        if (e.PropertyName is nameof(LightDeviceViewModel.IsOn) or nameof(LightDeviceViewModel.Brightness)
            or nameof(LightDeviceViewModel.GlowOpacity))
        {
            RefreshLighting();
        }
    }

    private void RefreshLighting()
    {
        var brightness = _lights
            .Where(light => light.IsOn)
            .Select(light => light.Brightness)
            .DefaultIfEmpty(0)
            .Max();
        LightOpacity = brightness <= 0 ? 0 : brightness / 100.0 * 0.62;
    }

    private static int ResolveFurnitureIndex(Guid id)
    {
        Span<byte> bytes = stackalloc byte[16];
        id.TryWriteBytes(bytes);
        var hash = 23;
        foreach (var value in bytes)
        {
            hash = unchecked(hash * 397 + value);
        }

        return (hash & int.MaxValue) % 4;
    }
}
