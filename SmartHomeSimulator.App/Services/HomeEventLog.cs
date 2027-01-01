using System.Collections.ObjectModel;
using System.Globalization;
using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.App.Services;

public sealed class HomeEventLog
{
    private const int MaxEntries = 50;

    private SmartHome? _home;

    public ObservableCollection<HomeEvent> Entries { get; } = [];

    public void Attach(SmartHome home)
    {
        ArgumentNullException.ThrowIfNull(home);
        Detach();
        _home = home;
        _home.Automation.RuleExecuted += OnRuleExecuted;
        foreach (var room in _home.Rooms)
        {
            foreach (var device in room.Devices)
            {
                SubscribeDevice(device);
            }
        }
    }

    public void Detach()
    {
        if (_home is null)
        {
            return;
        }

        _home.Automation.RuleExecuted -= OnRuleExecuted;
        foreach (var room in _home.Rooms)
        {
            foreach (var device in room.Devices)
            {
                UnsubscribeDevice(device);
            }
        }

        _home = null;
    }

    public void Clear()
    {
        Entries.Clear();
    }

    public void SubscribeDevice(Device device)
    {
        ArgumentNullException.ThrowIfNull(device);
        switch (device)
        {
            case TemperatureSensor temperatureSensor:
                temperatureSensor.TemperatureChanged -= OnTemperatureChanged;
                temperatureSensor.TemperatureChanged += OnTemperatureChanged;
                break;
            case MotionSensor motionSensor:
                motionSensor.MotionChanged -= OnMotionChanged;
                motionSensor.MotionChanged += OnMotionChanged;
                break;
        }
    }

    public void UnsubscribeDevice(Device device)
    {
        ArgumentNullException.ThrowIfNull(device);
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

    public void RecordHomeSaved(string homeName)
    {
        AddManagement($"Дом «{homeName}» сохранён");
    }

    public void RecordHomeLoaded(string homeName)
    {
        AddManagement($"Дом «{homeName}» загружен");
    }

    public void RecordRoomRenamed(Room room, string oldName)
    {
        AddManagement($"Комната «{oldName}» переименована в «{room.Name}»", room.Id);
    }

    public void RecordDeviceRenamed(Room room, Device device, string oldName)
    {
        AddManagement(
            $"{room.Name} | Устройство «{oldName}» переименовано в «{device.Name}»",
            room.Id,
            device.Id);
    }

    public void RecordRoomRemoved(Room room)
    {
        AddManagement($"Комната «{room.Name}» удалена", room.Id);
    }

    public void RecordDeviceRemoved(Room room, Device device)
    {
        AddManagement($"{room.Name} | Устройство «{device.Name}» удалено", room.Id, device.Id);
    }

    private void OnTemperatureChanged(object? sender, SensorReadingChangedEventArgs<double> args)
    {
        if (sender is TemperatureSensor sensor && FindRoom(sensor) is { } room)
        {
            var previous = FormatTemperature(args.PreviousValue);
            var current = FormatTemperature(args.CurrentValue);
            Add(new HomeEvent(
                args.OccurredAtUtc,
                HomeEventKind.Sensor,
                $"{room.Name} | {sensor.Name}: {previous} → {current} °C",
                room.Id,
                sensor.Id));
        }
    }

    private void OnMotionChanged(object? sender, SensorReadingChangedEventArgs<bool> args)
    {
        if (sender is MotionSensor sensor && FindRoom(sensor) is { } room)
        {
            var previous = DescribeMotion(args.PreviousValue);
            var current = DescribeMotion(args.CurrentValue);
            Add(new HomeEvent(
                args.OccurredAtUtc,
                HomeEventKind.Sensor,
                $"{room.Name} | {sensor.Name}: {previous} → {current}",
                room.Id,
                sensor.Id));
        }
    }

    private void OnRuleExecuted(object? sender, RuleExecutedEventArgs args)
    {
        var room = FindRoom(args.Rule.Source);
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
        Add(new HomeEvent(
            args.OccurredAtUtc,
            HomeEventKind.Automation,
            $"{roomName} | Правило «{args.Rule.Name}»: {deviceKind} «{deviceName}» {result}",
            room?.Id,
            target?.Id,
            args.Rule.Id,
            args.Rule.Source.Id,
            target?.Id));
    }

    private void AddManagement(string message, Guid? roomId = null, Guid? deviceId = null)
    {
        Add(new HomeEvent(DateTimeOffset.UtcNow, HomeEventKind.Management, message, roomId, deviceId));
    }

    private void Add(HomeEvent entry)
    {
        var index = 0;
        while (index < Entries.Count && Entries[index].OccurredAtUtc > entry.OccurredAtUtc)
        {
            index++;
        }

        Entries.Insert(index, entry);
        while (Entries.Count > MaxEntries)
        {
            Entries.RemoveAt(Entries.Count - 1);
        }
    }

    private Room? FindRoom(Device device)
    {
        if (_home is null)
        {
            return null;
        }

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
