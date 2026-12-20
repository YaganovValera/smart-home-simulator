using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Automation;
using SmartHomeSimulator.Core.Persistence;

namespace SmartHomeSimulator.App.ViewModels;

public class MainViewModel : ViewModelBase
{
    private const int MaxEventLogEntries = 50;
    private const string JsonFileFilter = "Конфигурация дома (*.json)|*.json";

    private readonly HomeJsonSerializer _serializer = new();
    private SmartHome _home;
    private Room? _selectedRoom;
    private DeviceViewModelBase? _selectedDevice;
    private object? _renameTarget;
    private string _renameName = string.Empty;
    private string _renameError = string.Empty;
    private string _newRoomName = string.Empty;
    private string _newLightName = string.Empty;
    private string _newAirConditionerName = string.Empty;
    private string _newTemperatureSensorName = string.Empty;
    private string _newMotionSensorName = string.Empty;

    public MainViewModel()
    {
        _home = new SmartHome("Умный дом");
        _home.Automation.RuleExecuted += OnRuleExecuted;
        Automation = new AutomationViewModel(_home.Automation);
        Rooms = [];
        Devices = [];
        EventLog = [];
        SaveHomeCommand = new RelayCommand(SaveHome);
        LoadHomeCommand = new RelayCommand(LoadHome);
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
        RenameRoomCommand = new RelayCommand(
            () => BeginRename(SelectedRoom, SelectedRoom?.Name), () => SelectedRoom is not null);
        RemoveRoomCommand = new RelayCommand(RemoveRoom, () => SelectedRoom is not null);
        RenameDeviceCommand = new RelayCommand(
            () => BeginRename(SelectedDevice, SelectedDevice?.Name), () => SelectedDevice is not null);
        RemoveDeviceCommand = new RelayCommand(RemoveDevice, () => SelectedDevice is not null);
        SaveRenameCommand = new RelayCommand(SaveRename, () => _renameTarget is not null);
        CancelRenameCommand = new RelayCommand(CancelRename, () => _renameTarget is not null);
    }

    public string HomeName => _home.Name;

    public AutomationViewModel Automation { get; private set; }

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
            CancelRename();
            SelectedDevice = null;
            OnPropertyChanged();
            RefreshDevices();
            Automation.UpdateRoom(value);
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public DeviceViewModelBase? SelectedDevice
    {
        get => _selectedDevice;
        set
        {
            if (_selectedDevice == value)
            {
                return;
            }

            _selectedDevice = value;
            if (IsRenamingDevice)
            {
                CancelRename();
            }

            OnPropertyChanged();
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool IsRenamingRoom => _renameTarget is Room;

    public bool IsRenamingDevice => _renameTarget is DeviceViewModelBase;

    public string RenameName
    {
        get => _renameName;
        set
        {
            if (_renameName == value)
            {
                return;
            }

            _renameName = value;
            OnPropertyChanged();
        }
    }

    public string RenameError
    {
        get => _renameError;
        private set
        {
            _renameError = value;
            OnPropertyChanged();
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

    public ICommand SaveHomeCommand { get; }

    public ICommand LoadHomeCommand { get; }

    public ICommand AddRoomCommand { get; }

    public ICommand AddLightCommand { get; }

    public ICommand AddAirConditionerCommand { get; }

    public ICommand AddTemperatureSensorCommand { get; }

    public ICommand AddMotionSensorCommand { get; }

    public ICommand RenameRoomCommand { get; }

    public ICommand RemoveRoomCommand { get; }

    public ICommand RenameDeviceCommand { get; }

    public ICommand RemoveDeviceCommand { get; }

    public ICommand SaveRenameCommand { get; }

    public ICommand CancelRenameCommand { get; }

    private void SaveHome()
    {
        var dialog = new SaveFileDialog { Filter = JsonFileFilter, DefaultExt = ".json" };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var json = _serializer.Serialize(_home);
            WriteConfiguration(dialog.FileName, json);
            AppendManagementEvent($"Дом «{HomeName}» сохранён");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or ArgumentException or InvalidOperationException or JsonException or NotSupportedException)
        {
            MessageBox.Show(exception.Message, "Не удалось сохранить дом", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static void WriteConfiguration(string path, string json)
    {
        var temporaryPath = Path.Combine(Path.GetDirectoryName(path)!, $".{Guid.NewGuid():N}.tmp");
        var temporaryFileCreated = false;
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                temporaryFileCreated = true;
                using var writer = new StreamWriter(stream);
                writer.Write(json);
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, path, overwrite: true);
            temporaryFileCreated = false;
        }
        finally
        {
            if (temporaryFileCreated)
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private void LoadHome()
    {
        var dialog = new OpenFileDialog { Filter = JsonFileFilter, DefaultExt = ".json" };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        SmartHome home;
        try
        {
            home = _serializer.Deserialize(File.ReadAllText(dialog.FileName));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or ArgumentException or JsonException or NotSupportedException)
        {
            MessageBox.Show(exception.Message, "Не удалось загрузить дом", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var confirmation = MessageBox.Show(
            $"Загрузить дом «{home.Name}»? Текущая конфигурация будет заменена.",
            "Подтверждение загрузки", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (confirmation == MessageBoxResult.Yes)
        {
            ReplaceHome(home);
        }
    }

    private void ReplaceHome(SmartHome home)
    {
        SelectedRoom = null;
        _home.Automation.RuleExecuted -= OnRuleExecuted;
        foreach (var room in _home.Rooms)
        {
            foreach (var device in room.Devices)
            {
                UnsubscribeSensor(device);
            }
        }

        foreach (var rule in _home.Automation.Rules.ToArray())
        {
            _home.Automation.RemoveRule(rule.Id);
        }

        _home = home;
        _home.Automation.RuleExecuted += OnRuleExecuted;
        Automation = new AutomationViewModel(_home.Automation);
        OnPropertyChanged(nameof(Automation));
        OnPropertyChanged(nameof(HomeName));

        Rooms.Clear();
        foreach (var room in _home.Rooms)
        {
            foreach (var device in room.Devices)
            {
                SubscribeSensor(device);
            }

            Rooms.Add(room);
        }

        SelectedRoom = Rooms.FirstOrDefault();
        NewRoomName = string.Empty;
        NewLightName = string.Empty;
        NewAirConditionerName = string.Empty;
        NewTemperatureSensorName = string.Empty;
        NewMotionSensorName = string.Empty;
        EventLog.Clear();
        AppendManagementEvent($"Дом «{HomeName}» загружен");
        CommandManager.InvalidateRequerySuggested();
    }

    private void BeginRename(object? target, string? name)
    {
        _renameTarget = target;
        RenameName = name ?? string.Empty;
        RenameError = string.Empty;
        OnPropertyChanged(nameof(IsRenamingRoom));
        OnPropertyChanged(nameof(IsRenamingDevice));
        CommandManager.InvalidateRequerySuggested();
    }

    private void CancelRename()
    {
        BeginRename(null, null);
    }

    private void SaveRename()
    {
        try
        {
            switch (_renameTarget)
            {
                case Room room:
                    var oldRoomName = room.Name;
                    room.Rename(RenameName);
                    AppendManagementEvent($"Комната «{oldRoomName}» переименована в «{room.Name}»");
                    break;
                case DeviceViewModelBase device:
                    var oldDeviceName = device.Name;
                    device.Rename(RenameName);
                    Automation.RefreshDeviceNames();
                    AppendManagementEvent(
                        $"{SelectedRoom?.Name} | Устройство «{oldDeviceName}» переименовано в «{device.Name}»");
                    break;
            }

            CancelRename();
        }
        catch (ArgumentException exception)
        {
            RenameError = exception.Message;
        }
    }

    private void RemoveRoom()
    {
        var room = SelectedRoom;
        if (room is null || !ConfirmRemoval(
                $"Удалить комнату «{room.Name}»? Её устройства и связанные правила будут удалены."))
        {
            return;
        }

        var devices = room.Devices.ToArray();
        _home.RemoveRoom(room.Id);
        foreach (var device in devices)
        {
            UnsubscribeSensor(device);
        }

        Rooms.Remove(room);
        SelectedRoom = Rooms.FirstOrDefault();
        Automation.ClearDraft();
        AppendManagementEvent($"Комната «{room.Name}» удалена");
    }

    private void RemoveDevice()
    {
        var room = SelectedRoom;
        var viewModel = SelectedDevice;
        if (room is null || viewModel is null || !ConfirmRemoval(
                $"Удалить устройство «{viewModel.Name}»? Связанные правила будут удалены."))
        {
            return;
        }

        _home.RemoveDevice(room.Id, viewModel.Device.Id);
        UnsubscribeSensor(viewModel.Device);
        (viewModel as IDisposable)?.Dispose();
        SelectedDevice = null;
        Devices.Remove(viewModel);
        Automation.RefreshDeviceOptions();
        Automation.RefreshDisplayedRules();
        AppendManagementEvent($"{room.Name} | Устройство «{viewModel.Name}» удалено");
    }

    private static bool ConfirmRemoval(string message)
    {
        return MessageBox.Show(message, "Подтверждение удаления", MessageBoxButton.YesNo,
            MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    private void AppendManagementEvent(string message)
    {
        var time = DateTime.Now.ToString("HH:mm:ss", CultureInfo.CurrentCulture);
        AppendEvent($"{time} | {message}");
    }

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
        SubscribeSensor(sensor);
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
        SubscribeSensor(sensor);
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
                    Devices.Add(new TemperatureSensorViewModel(temperatureSensor));
                    break;
                case MotionSensor motionSensor:
                    Devices.Add(new MotionSensorViewModel(motionSensor));
                    break;
            }
        }
    }

    private void SubscribeSensor(Device device)
    {
        switch (device)
        {
            case TemperatureSensor temperatureSensor:
                temperatureSensor.TemperatureChanged += OnTemperatureChanged;
                break;
            case MotionSensor motionSensor:
                motionSensor.MotionChanged += OnMotionChanged;
                break;
        }
    }

    private void UnsubscribeSensor(Device device)
    {
        switch (device)
        {
            case TemperatureSensor temperatureSensor:
                temperatureSensor.TemperatureChanged -= OnTemperatureChanged;
                break;
            case MotionSensor motionSensor:
                motionSensor.MotionChanged -= OnMotionChanged;
                break;
        }
    }

    private void OnTemperatureChanged(object? sender, SensorReadingChangedEventArgs<double> args)
    {
        if (sender is TemperatureSensor sensor && FindRoom(sensor) is { } room)
        {
            AppendTemperatureEvent(room, sensor, args);
        }
    }

    private void OnMotionChanged(object? sender, SensorReadingChangedEventArgs<bool> args)
    {
        if (sender is MotionSensor sensor && FindRoom(sensor) is { } room)
        {
            AppendMotionEvent(room, sensor, args);
        }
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
