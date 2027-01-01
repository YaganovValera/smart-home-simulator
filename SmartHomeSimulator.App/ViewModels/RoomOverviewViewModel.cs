using System.Collections.ObjectModel;
using System.ComponentModel;
using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public sealed class RoomOverviewViewModel : ViewModelBase, IDisposable
{
    private readonly Room _room;
    private bool _isSelected;
    private double _lightOpacity;
    private string _interiorKind;

    public RoomOverviewViewModel(Room room, IEnumerable<DeviceViewModelBase> devices)
    {
        _room = room;
        _room.PropertyChanged += OnRoomPropertyChanged;
        Devices = new ObservableCollection<DeviceViewModelBase>(devices);
        TemperatureSensors = [];
        Lights = [];
        foreach (var device in Devices)
        {
            device.PropertyChanged += OnDevicePropertyChanged;
            if (device is TemperatureSensorViewModel temperature)
            {
                TemperatureSensors.Add(temperature);
            }

            if (device is LightDeviceViewModel light)
            {
                Lights.Add(light);
            }
        }

        _interiorKind = ResolveInteriorKind(_room.Name);
        RefreshLighting();
    }

    public Room Room => _room;

    public Guid Id => _room.Id;

    public string Name => _room.Name;

    public string InteriorKind => _interiorKind;

    public ObservableCollection<DeviceViewModelBase> Devices { get; }

    public ObservableCollection<TemperatureSensorViewModel> TemperatureSensors { get; }

    public ObservableCollection<LightDeviceViewModel> Lights { get; }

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
        if (e.PropertyName != nameof(Room.Name))
        {
            return;
        }

        OnPropertyChanged(nameof(Name));
        var interiorKind = ResolveInteriorKind(_room.Name);
        if (_interiorKind == interiorKind)
        {
            return;
        }

        _interiorKind = interiorKind;
        OnPropertyChanged(nameof(InteriorKind));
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
        var brightness = Lights
            .Where(light => light.IsOn)
            .Select(light => light.Brightness)
            .DefaultIfEmpty(0)
            .Max();
        LightOpacity = brightness / 100.0 * 0.28;
    }

    private static string ResolveInteriorKind(string name)
    {
        if (ContainsAny(name, "гостин", "зал", "living"))
        {
            return "Living";
        }

        if (ContainsAny(name, "спальн", "bedroom"))
        {
            return "Bedroom";
        }

        if (ContainsAny(name, "кухн", "kitchen"))
        {
            return "Kitchen";
        }

        return "Neutral";
    }

    private static bool ContainsAny(string name, params string[] parts)
    {
        return parts.Any(part => name.Contains(part, StringComparison.OrdinalIgnoreCase));
    }
}
