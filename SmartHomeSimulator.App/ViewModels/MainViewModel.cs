using System.Collections.ObjectModel;
using System.Windows.Input;
using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly SmartHome _home;
    private Room? _selectedRoom;
    private string _newRoomName = string.Empty;
    private string _newLightName = string.Empty;

    public MainViewModel()
    {
        _home = new SmartHome("Умный дом");
        Rooms = [];
        Devices = [];
        AddRoomCommand = new RelayCommand(AddRoom, () => !string.IsNullOrWhiteSpace(NewRoomName));
        AddLightCommand = new RelayCommand(
            AddLight,
            () => SelectedRoom is not null && !string.IsNullOrWhiteSpace(NewLightName));
    }

    public string HomeName => _home.Name;

    public ObservableCollection<Room> Rooms { get; }

    public ObservableCollection<LightDeviceViewModel> Devices { get; }

    public Room? SelectedRoom
    {
        get => _selectedRoom;
        set
        {
            if (_selectedRoom == value)
            {
                return;
            }

            _selectedRoom = value;
            OnPropertyChanged();
            RefreshDevices();
        }
    }

    public string NewRoomName
    {
        get => _newRoomName;
        set
        {
            if (_newRoomName == value)
            {
                return;
            }

            _newRoomName = value;
            OnPropertyChanged();
        }
    }

    public string NewLightName
    {
        get => _newLightName;
        set
        {
            if (_newLightName == value)
            {
                return;
            }

            _newLightName = value;
            OnPropertyChanged();
        }
    }

    public ICommand AddRoomCommand { get; }

    public ICommand AddLightCommand { get; }

    private void AddRoom()
    {
        var room = new Room(NewRoomName);
        _home.AddRoom(room);
        Rooms.Add(room);
        NewRoomName = string.Empty;
        SelectedRoom = room;
    }

    private void AddLight()
    {
        if (SelectedRoom is null)
        {
            return;
        }

        var light = new LightDevice(NewLightName);
        SelectedRoom.AddDevice(light);
        Devices.Add(new LightDeviceViewModel(light));
        NewLightName = string.Empty;
    }

    private void RefreshDevices()
    {
        Devices.Clear();

        if (SelectedRoom is null)
        {
            return;
        }

        foreach (var device in SelectedRoom.Devices)
        {
            if (device is LightDevice light)
            {
                Devices.Add(new LightDeviceViewModel(light));
            }
        }
    }
}
