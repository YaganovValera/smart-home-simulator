using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public sealed class HomeOverviewViewModel : ViewModelBase, IDisposable
{
    private readonly Action<Room> _selectRoom;
    private readonly Action<DeviceViewModelBase> _selectDevice;
    private RoomOverviewViewModel? _selectedRoom;
    private DeviceViewModelBase? _selectedDevice;
    private int _roomCount;
    private int _deviceCount;
    private int _activeDeviceCount;
    private string _lastAutomationText = string.Empty;

    public HomeOverviewViewModel(Action<Room> selectRoom, Action<DeviceViewModelBase> selectDevice)
    {
        _selectRoom = selectRoom;
        _selectDevice = selectDevice;
        Rooms = [];
        SelectRoomCommand = new RelayCommand(parameter =>
        {
            if (parameter is RoomOverviewViewModel room)
            {
                _selectRoom(room.Room);
            }
        });
        SelectDeviceCommand = new RelayCommand(parameter =>
        {
            if (parameter is DeviceViewModelBase device)
            {
                _selectDevice(device);
            }
        });
    }

    public ObservableCollection<RoomOverviewViewModel> Rooms { get; }

    public ICommand SelectRoomCommand { get; }

    public ICommand SelectDeviceCommand { get; }

    public RoomOverviewViewModel? SelectedRoom
    {
        get => _selectedRoom;
        private set
        {
            if (_selectedRoom == value)
            {
                return;
            }

            if (_selectedRoom is not null)
            {
                _selectedRoom.IsSelected = false;
            }

            _selectedRoom = value;
            if (_selectedRoom is not null)
            {
                _selectedRoom.IsSelected = true;
            }

            OnPropertyChanged();
        }
    }

    public DeviceViewModelBase? SelectedDevice
    {
        get => _selectedDevice;
        private set
        {
            if (_selectedDevice == value)
            {
                return;
            }

            if (_selectedDevice is not null)
            {
                _selectedDevice.IsSelected = false;
            }

            _selectedDevice = value;
            if (_selectedDevice is not null)
            {
                _selectedDevice.IsSelected = true;
            }

            OnPropertyChanged();
        }
    }

    public int RoomCount
    {
        get => _roomCount;
        private set
        {
            if (_roomCount == value)
            {
                return;
            }

            _roomCount = value;
            OnPropertyChanged();
        }
    }

    public int DeviceCount
    {
        get => _deviceCount;
        private set
        {
            if (_deviceCount == value)
            {
                return;
            }

            _deviceCount = value;
            OnPropertyChanged();
        }
    }

    public string LastAutomationText
    {
        get => _lastAutomationText;
        private set
        {
            if (_lastAutomationText == value)
            {
                return;
            }

            _lastAutomationText = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasLastAutomation));
        }
    }

    public bool HasLastAutomation => !string.IsNullOrEmpty(_lastAutomationText);

    public int ActiveDeviceCount
    {
        get => _activeDeviceCount;
        private set
        {
            if (_activeDeviceCount == value)
            {
                return;
            }

            _activeDeviceCount = value;
            OnPropertyChanged();
        }
    }

    public void Rebuild(SmartHome home, Func<Device, DeviceViewModelBase> getDeviceViewModel)
    {
        ClearRooms();
        foreach (var room in home.Rooms)
        {
            var devices = room.Devices.Select(getDeviceViewModel).ToArray();
            var roomOverview = new RoomOverviewViewModel(room, devices);
            foreach (var device in devices)
            {
                device.PropertyChanged += OnDevicePropertyChanged;
            }

            Rooms.Add(roomOverview);
        }

        RefreshStatistics();
    }

    public void SetLastAutomation(string text)
    {
        LastAutomationText = text;
    }

    public void ClearLastAutomation()
    {
        LastAutomationText = string.Empty;
    }

    public void SyncSelection(Room? room, DeviceViewModelBase? device)
    {
        SelectedRoom = room is null ? null : Rooms.FirstOrDefault(item => item.Id == room.Id);
        SelectedDevice = device;
    }

    public void Dispose()
    {
        ClearRooms();
    }

    private void ClearRooms()
    {
        foreach (var room in Rooms)
        {
            foreach (var device in room.Devices)
            {
                device.PropertyChanged -= OnDevicePropertyChanged;
            }

            room.Dispose();
        }

        Rooms.Clear();
        SelectedRoom = null;
        SelectedDevice = null;
    }

    private void OnDevicePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LightDeviceViewModel.IsOn)
            || e.PropertyName == nameof(AirConditionerDeviceViewModel.IsOn))
        {
            RefreshStatistics();
        }
    }

    private void RefreshStatistics()
    {
        RoomCount = Rooms.Count;
        DeviceCount = Rooms.Sum(room => room.Devices.Count);
        ActiveDeviceCount = Rooms.SelectMany(room => room.Devices).Count(IsActiveSwitchable);
    }

    private static bool IsActiveSwitchable(DeviceViewModelBase device)
    {
        return device switch
        {
            LightDeviceViewModel light => light.IsOn,
            AirConditionerDeviceViewModel air => air.IsOn,
            _ => false
        };
    }
}
