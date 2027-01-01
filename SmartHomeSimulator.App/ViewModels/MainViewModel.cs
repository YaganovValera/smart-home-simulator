using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using SmartHomeSimulator.App.Services;
using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.App.ViewModels;

public class MainViewModel : ViewModelBase
{
    private const string JsonFileFilter = "Конфигурация дома (*.json)|*.json";

    private readonly HomeFileService _fileService = new();
    private readonly HomeEventLog _eventLog = new();
    private readonly Dictionary<Guid, DeviceViewModelBase> _deviceViewModels = [];
    private SmartHome _home;
    private Room? _selectedRoom;
    private DeviceViewModelBase? _selectedDevice;
    private object? _renameTarget;
    private string _renameName = string.Empty;
    private string _renameError = string.Empty;
    private string _newRoomName = string.Empty;
    private string _newDeviceName = string.Empty;
    private DeviceTypeOption? _selectedDeviceType;
    private int _selectedTabIndex;

    public MainViewModel()
    {
        _home = new SmartHome("Умный дом");
        _eventLog.Attach(_home);
        Automation = new AutomationViewModel(_home, GetOrCreateDeviceViewModel);
        Overview = new HomeOverviewViewModel(SelectRoomFromOverview, SelectDeviceFromOverview);
        EventLog.CollectionChanged += OnEventLogChanged;
        Rooms = [];
        Devices = [];
        SaveHomeCommand = new RelayCommand(SaveHome);
        LoadHomeCommand = new RelayCommand(LoadHome);
        AddRoomCommand = new RelayCommand(AddRoom, () => !string.IsNullOrWhiteSpace(NewRoomName));
        SelectedDeviceType = DeviceTypes[0];
        AddDeviceCommand = new RelayCommand(AddDevice, CanAddDevice);
        RenameRoomCommand = new RelayCommand(
            () => BeginRename(SelectedRoom, SelectedRoom?.Name), () => SelectedRoom is not null);
        RemoveRoomCommand = new RelayCommand(RemoveRoom, () => SelectedRoom is not null);
        RenameDeviceCommand = new RelayCommand(
            () => BeginRename(SelectedDevice, SelectedDevice?.Name), () => SelectedDevice is not null);
        RemoveDeviceCommand = new RelayCommand(RemoveDevice, () => SelectedDevice is not null);
        SaveRenameCommand = new RelayCommand(SaveRename, () => _renameTarget is not null);
        CancelRenameCommand = new RelayCommand(CancelRename, () => _renameTarget is not null);
        RefreshOverview();
    }

    public string HomeName => _home.Name;

    public AutomationViewModel Automation { get; private set; }

    public HomeOverviewViewModel Overview { get; }

    public ObservableCollection<Room> Rooms { get; }

    public ObservableCollection<DeviceViewModelBase> Devices { get; }

    public ObservableCollection<HomeEvent> EventLog => _eventLog.Entries;

    public int SelectedTabIndex
    {
        get => _selectedTabIndex;
        set
        {
            if (_selectedTabIndex == value)
            {
                return;
            }

            _selectedTabIndex = value;
            OnPropertyChanged();
        }
    }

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
            Overview.SyncSelection(_selectedRoom, _selectedDevice);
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
            Overview.SyncSelection(_selectedRoom, _selectedDevice);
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

    public IReadOnlyList<DeviceTypeOption> DeviceTypes { get; } =
    [
        new("Лампа", name => new LightDevice(name)),
        new("Кондиционер", name => new AirConditionerDevice(name)),
        new("Датчик температуры", name => new TemperatureSensor(name)),
        new("Датчик движения", name => new MotionSensor(name))
    ];

    public DeviceTypeOption? SelectedDeviceType
    {
        get => _selectedDeviceType;
        set
        {
            if (_selectedDeviceType == value)
            {
                return;
            }

            _selectedDeviceType = value;
            OnPropertyChanged();
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string NewDeviceName
    {
        get => _newDeviceName;
        set
        {
            if (_newDeviceName == value)
            {
                return;
            }

            _newDeviceName = value;
            OnPropertyChanged();
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public ICommand SaveHomeCommand { get; }

    public ICommand LoadHomeCommand { get; }

    public ICommand AddRoomCommand { get; }

    public ICommand AddDeviceCommand { get; }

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
            _fileService.Save(dialog.FileName, _home);
            _eventLog.RecordHomeSaved(HomeName);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or ArgumentException or InvalidOperationException or JsonException or NotSupportedException)
        {
            MessageBox.Show(exception.Message, "Не удалось сохранить дом", MessageBoxButton.OK, MessageBoxImage.Error);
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
            home = _fileService.Load(dialog.FileName);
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
        _eventLog.Detach();
        foreach (var rule in _home.Automation.Rules.ToArray())
        {
            _home.RemoveRule(rule.Id);
        }

        Automation.Dispose();
        DisposeDeviceViewModels();
        _home = home;
        _eventLog.Attach(_home);
        Automation = new AutomationViewModel(_home, GetOrCreateDeviceViewModel);
        OnPropertyChanged(nameof(Automation));
        Overview.ClearLastAutomation();
        OnPropertyChanged(nameof(HomeName));

        Rooms.Clear();
        foreach (var room in _home.Rooms)
        {
            foreach (var device in room.Devices)
            {
                GetOrCreateDeviceViewModel(device);
            }

            Rooms.Add(room);
        }

        RefreshOverview();
        SelectedRoom = Rooms.FirstOrDefault();
        NewRoomName = string.Empty;
        NewDeviceName = string.Empty;
        SelectedDeviceType = DeviceTypes[0];
        _eventLog.Clear();
        _eventLog.RecordHomeLoaded(HomeName);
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
                    _eventLog.RecordRoomRenamed(room, oldRoomName);
                    break;
                case DeviceViewModelBase device:
                    var oldDeviceName = device.Name;
                    device.Rename(RenameName);
                    Automation.RefreshDeviceNames();
                    if (SelectedRoom is { } selectedRoom)
                    {
                        _eventLog.RecordDeviceRenamed(selectedRoom, device.Device, oldDeviceName);
                    }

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
            _eventLog.UnsubscribeDevice(device);
            DisposeDeviceViewModel(device.Id);
        }

        Rooms.Remove(room);
        SelectedRoom = Rooms.FirstOrDefault();
        Automation.ClearDraft();
        RefreshOverview();
        _eventLog.RecordRoomRemoved(room);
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
        _eventLog.UnsubscribeDevice(viewModel.Device);
        SelectedDevice = null;
        Devices.Remove(viewModel);
        DisposeDeviceViewModel(viewModel.Id);
        Automation.RefreshDeviceOptions();
        Automation.RefreshDisplayedRules();
        RefreshOverview();
        _eventLog.RecordDeviceRemoved(room, viewModel.Device);
    }

    private static bool ConfirmRemoval(string message)
    {
        return MessageBox.Show(message, "Подтверждение удаления", MessageBoxButton.YesNo,
            MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    private void AddRoom()
    {
        var room = new Room(NewRoomName);
        _home.AddRoom(room);
        Rooms.Add(room);
        NewRoomName = string.Empty;
        RefreshOverview();
        SelectedRoom = room;
    }

    private bool CanAddDevice()
    {
        return SelectedRoom is not null && SelectedDeviceType is not null
            && !string.IsNullOrWhiteSpace(NewDeviceName);
    }

    private void AddDevice()
    {
        if (SelectedRoom is not { } room || SelectedDeviceType is not { } type
            || string.IsNullOrWhiteSpace(NewDeviceName))
        {
            return;
        }

        var device = type.Create(NewDeviceName);
        _home.AddDevice(room.Id, device);
        _eventLog.SubscribeDevice(device);
        var viewModel = GetOrCreateDeviceViewModel(device);
        Devices.Add(viewModel);
        NewDeviceName = string.Empty;
        Automation.RefreshDeviceOptions();
        RefreshOverview();
        Overview.SyncSelection(SelectedRoom, SelectedDevice);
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
            Devices.Add(GetOrCreateDeviceViewModel(device));
        }
    }

    private DeviceViewModelBase GetOrCreateDeviceViewModel(Device device)
    {
        if (_deviceViewModels.TryGetValue(device.Id, out var existing))
        {
            return existing;
        }

        DeviceViewModelBase viewModel = device switch
        {
            LightDevice light => new LightDeviceViewModel(light),
            AirConditionerDevice airConditioner => new AirConditionerDeviceViewModel(airConditioner),
            TemperatureSensor temperatureSensor => new TemperatureSensorViewModel(temperatureSensor),
            MotionSensor motionSensor => new MotionSensorViewModel(motionSensor),
            _ => throw new InvalidOperationException($"Неизвестный тип устройства: {device.GetType().Name}.")
        };
        _deviceViewModels.Add(device.Id, viewModel);
        return viewModel;
    }

    private void DisposeDeviceViewModel(Guid deviceId)
    {
        if (!_deviceViewModels.Remove(deviceId, out var viewModel))
        {
            return;
        }

        (viewModel as IDisposable)?.Dispose();
    }

    private void DisposeDeviceViewModels()
    {
        foreach (var viewModel in _deviceViewModels.Values)
        {
            (viewModel as IDisposable)?.Dispose();
        }

        _deviceViewModels.Clear();
        Devices.Clear();
    }

    private void RefreshOverview()
    {
        Overview.Rebuild(_home, GetDeviceViewModel);
        Overview.SyncSelection(_selectedRoom, _selectedDevice);
    }

    private DeviceViewModelBase GetDeviceViewModel(Device device)
    {
        return GetOrCreateDeviceViewModel(device);
    }

    private void SelectRoomFromOverview(Room room)
    {
        SelectedRoom = room;
    }

    private void OnEventLogChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            Automation.ClearExecutions();
            Overview.ClearLastAutomation();
            return;
        }

        if (e.NewItems is null)
        {
            return;
        }

        foreach (HomeEvent homeEvent in e.NewItems)
        {
            if (homeEvent.Kind != HomeEventKind.Automation || homeEvent.RuleId is not Guid ruleId)
            {
                continue;
            }

            var deviceName = ResolveDeviceName(homeEvent.TargetDeviceId);
            Automation.RecordExecution(ruleId, homeEvent.OccurredAtUtc, deviceName);
            Overview.SetLastAutomation(FormatLastAutomation(homeEvent, deviceName));
        }
    }

    private string FormatLastAutomation(HomeEvent homeEvent, string deviceName)
    {
        var ruleName = _home.Automation.Rules.FirstOrDefault(rule => rule.Id == homeEvent.RuleId)?.Name
            ?? "правило";
        var time = homeEvent.OccurredAtUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.CurrentCulture);
        return $"{time} | «{ruleName}» → {deviceName}";
    }

    private string ResolveDeviceName(Guid? deviceId)
    {
        if (deviceId is Guid id && _deviceViewModels.TryGetValue(id, out var viewModel))
        {
            return viewModel.Name;
        }

        return "устройство";
    }

    private void SelectDeviceFromOverview(DeviceViewModelBase device)
    {
        var room = FindRoom(device.Device);
        if (room is not null && !ReferenceEquals(SelectedRoom, room))
        {
            SelectedRoom = room;
        }

        SelectedDevice = device;
    }

    private Room? FindRoom(Device device)
    {
        return _home.Rooms.FirstOrDefault(room => room.Devices.Any(existing => existing.Id == device.Id));
    }

    public sealed record DeviceTypeOption(string Name, Func<string, Device> Create);
}
