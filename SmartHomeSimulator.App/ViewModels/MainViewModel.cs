using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.App.ViewModels;

public class MainViewModel : ViewModelBase
{
    private const int MaxEventLogEntries = 50;

    private readonly SmartHome _home;
    private readonly AutomationEngine _engine;
    private readonly HashSet<Guid> _subscribedSensorIds = [];
    private Room? _selectedRoom;
    private string _newRoomName = string.Empty;
    private string _newLightName = string.Empty;
    private string _newAirConditionerName = string.Empty;
    private string _newTemperatureSensorName = string.Empty;
    private string _newMotionSensorName = string.Empty;

    public MainViewModel()
    {
        _home = new SmartHome("Умный дом");
        _engine = new AutomationEngine();
        _engine.RuleExecuted += OnRuleExecuted;
        Automation = new AutomationViewModel(_engine);
        Rooms = [];
        Devices = [];
        EventLog = [];
        AddRoomCommand = new RelayCommand(AddRoom, () => !string.IsNullOrWhiteSpace(NewRoomName));
        AddLightCommand = new RelayCommand(
            AddLight,
            () => SelectedRoom is not null && !string.IsNullOrWhiteSpace(NewLightName));
        AddAirConditionerCommand = new RelayCommand(
            AddAirConditioner,
            () => SelectedRoom is not null && !string.IsNullOrWhiteSpace(NewAirConditionerName));
        AddTemperatureSensorCommand = new RelayCommand(
            AddTemperatureSensor,
            () => SelectedRoom is not null && !string.IsNullOrWhiteSpace(NewTemperatureSensorName));
        AddMotionSensorCommand = new RelayCommand(
            AddMotionSensor,
            () => SelectedRoom is not null && !string.IsNullOrWhiteSpace(NewMotionSensorName));
    }

    public string HomeName => _home.Name;

    public AutomationViewModel Automation { get; }

    public ObservableCollection<Room> Rooms { get; }

    public ObservableCollection<DeviceViewModelBase> Devices { get; }

    public ObservableCollection<string> EventLog { get; }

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
            Automation.UpdateRoom(value);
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

    public string NewAirConditionerName
    {
        get => _newAirConditionerName;
        set
        {
            if (_newAirConditionerName == value)
            {
                return;
            }

            _newAirConditionerName = value;
            OnPropertyChanged();
        }
    }

    public string NewTemperatureSensorName
    {
        get => _newTemperatureSensorName;
        set
        {
            if (_newTemperatureSensorName == value)
            {
                return;
            }

            _newTemperatureSensorName = value;
            OnPropertyChanged();
        }
    }

    public string NewMotionSensorName
    {
        get => _newMotionSensorName;
        set
        {
            if (_newMotionSensorName == value)
            {
                return;
            }

            _newMotionSensorName = value;
            OnPropertyChanged();
        }
    }

    public ICommand AddRoomCommand { get; }

    public ICommand AddLightCommand { get; }

    public ICommand AddAirConditionerCommand { get; }

    public ICommand AddTemperatureSensorCommand { get; }

    public ICommand AddMotionSensorCommand { get; }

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
        Automation.RefreshDeviceOptions();
    }

    private void AddAirConditioner()
    {
        if (SelectedRoom is null)
        {
            return;
        }

        var airConditioner = new AirConditionerDevice(NewAirConditionerName);
        SelectedRoom.AddDevice(airConditioner);
        Devices.Add(new AirConditionerDeviceViewModel(airConditioner));
        NewAirConditionerName = string.Empty;
        Automation.RefreshDeviceOptions();
    }

    private void AddTemperatureSensor()
    {
        if (SelectedRoom is null)
        {
            return;
        }

        var sensor = new TemperatureSensor(NewTemperatureSensorName);
        SelectedRoom.AddDevice(sensor);
        SubscribeSensor(SelectedRoom, sensor);
        Devices.Add(new TemperatureSensorViewModel(sensor));
        NewTemperatureSensorName = string.Empty;
        Automation.RefreshDeviceOptions();
    }

    private void AddMotionSensor()
    {
        if (SelectedRoom is null)
        {
            return;
        }

        var sensor = new MotionSensor(NewMotionSensorName);
        SelectedRoom.AddDevice(sensor);
        SubscribeSensor(SelectedRoom, sensor);
        Devices.Add(new MotionSensorViewModel(sensor));
        NewMotionSensorName = string.Empty;
        Automation.RefreshDeviceOptions();
    }

    private void RefreshDevices()
    {
        foreach (var viewModel in Devices.ToList())
        {
            if (viewModel is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        Devices.Clear();

        if (SelectedRoom is null)
        {
            return;
        }

        foreach (var device in SelectedRoom.Devices)
        {
            switch (device)
            {
                case LightDevice light:
                    Devices.Add(new LightDeviceViewModel(light));
                    break;
                case AirConditionerDevice airConditioner:
                    Devices.Add(new AirConditionerDeviceViewModel(airConditioner));
                    break;
                case TemperatureSensor temperatureSensor:
                    SubscribeSensor(SelectedRoom, temperatureSensor);
                    Devices.Add(new TemperatureSensorViewModel(temperatureSensor));
                    break;
                case MotionSensor motionSensor:
                    SubscribeSensor(SelectedRoom, motionSensor);
                    Devices.Add(new MotionSensorViewModel(motionSensor));
                    break;
            }
        }
    }

    private void SubscribeSensor(Room room, TemperatureSensor sensor)
    {
        if (!_subscribedSensorIds.Add(sensor.Id))
        {
            return;
        }

        sensor.TemperatureChanged += (_, args) => AppendTemperatureEvent(room, sensor, args);
    }

    private void SubscribeSensor(Room room, MotionSensor sensor)
    {
        if (!_subscribedSensorIds.Add(sensor.Id))
        {
            return;
        }

        sensor.MotionChanged += (_, args) => AppendMotionEvent(room, sensor, args);
    }

    private void OnRuleExecuted(object? sender, RuleExecutedEventArgs args)
    {
        var room = FindRoom(args.Rule.Source);
        var time = args.OccurredAtUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.CurrentCulture);
        var target = args.Rule.Target as Device;
        var deviceKind = target switch
        {
            AirConditionerDevice => "кондиционер",
            LightDevice => "лампа",
            _ => "устройство"
        };
        var deviceName = target?.Name ?? "устройство";
        var result = DescribePowerResult(target, args.Rule.Action);
        var roomName = room?.Name ?? "—";
        AppendEvent(
            $"{time} | {roomName} | Правило «{args.Rule.Name}»: {deviceKind} «{deviceName}» {result}");
    }

    private void AppendTemperatureEvent(
        Room room,
        TemperatureSensor sensor,
        SensorReadingChangedEventArgs<double> args)
    {
        var time = args.OccurredAtUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.CurrentCulture);
        var previous = FormatTemperature(args.PreviousValue);
        var current = FormatTemperature(args.CurrentValue);
        AppendEvent($"{time} | {room.Name} | {sensor.Name}: {previous} → {current} °C");
    }

    private void AppendMotionEvent(
        Room room,
        MotionSensor sensor,
        SensorReadingChangedEventArgs<bool> args)
    {
        var time = args.OccurredAtUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.CurrentCulture);
        var previous = DescribeMotion(args.PreviousValue);
        var current = DescribeMotion(args.CurrentValue);
        AppendEvent($"{time} | {room.Name} | {sensor.Name}: {previous} → {current}");
    }

    private void AppendEvent(string message)
    {
        EventLog.Insert(0, message);

        while (EventLog.Count > MaxEventLogEntries)
        {
            EventLog.RemoveAt(EventLog.Count - 1);
        }
    }

    private Room? FindRoom(Device device)
    {
        foreach (var room in _home.Rooms)
        {
            if (room.Devices.Any(existing => existing.Id == device.Id))
            {
                return room;
            }
        }

        return null;
    }

    private static string DescribePowerResult(Device? target, AutomationAction action)
    {
        var turnedOn = action == AutomationAction.TurnOn;
        if (target is LightDevice)
        {
            return turnedOn ? "включена" : "выключена";
        }

        return turnedOn ? "включён" : "выключен";
    }

    private static string DescribeMotion(bool detected)
    {
        return detected ? "движение обнаружено" : "нет движения";
    }

    private static string FormatTemperature(double temperature)
    {
        return temperature.ToString("0.#", CultureInfo.CurrentCulture);
    }
}
