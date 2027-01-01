using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.Core;

public class SmartHome
{
    private readonly List<Room> _rooms = [];
    private readonly AutomationEngine _automation = new();

    public SmartHome(string name)
        : this(Guid.NewGuid(), name)
    {
    }

    internal SmartHome(Guid id, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название не может быть пустым.", nameof(name));
        }

        Name = name.Trim();
        Id = id;
    }

    public Guid Id { get; }

    public string Name { get; }

    public IReadOnlyList<Room> Rooms => _rooms.AsReadOnly();

    public AutomationEngine Automation => _automation;

    public void AddRoom(Room room)
    {
        ArgumentNullException.ThrowIfNull(room);
        if (_rooms.Any(existing => existing.Id == room.Id || ReferenceEquals(existing, room)))
        {
            throw new InvalidOperationException("Комната уже добавлена в дом.");
        }

        foreach (var device in room.Devices)
        {
            EnsureDeviceIsNotInHome(device);
        }

        _rooms.Add(room);
    }

    public void AddDevice(Guid roomId, Device device)
    {
        ArgumentNullException.ThrowIfNull(device);
        var room = FindRoom(roomId);
        EnsureDeviceIsNotInHome(device);
        room.AddDevice(device);
    }

    public void AddRule(AutomationRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        var sourceRoom = FindRoomContaining(rule.Source)
            ?? throw new InvalidOperationException("Источник правила не принадлежит дому.");
        if (rule.Target is not Device target)
        {
            throw new InvalidOperationException("Цель правила должна быть устройством.");
        }

        var targetRoom = FindRoomContaining(target)
            ?? throw new InvalidOperationException("Цель правила не принадлежит дому.");
        if (sourceRoom.Id != targetRoom.Id)
        {
            throw new InvalidOperationException("Источник и цель правила должны находиться в одной комнате.");
        }

        _automation.AddRule(rule);
    }

    public void RemoveRule(Guid ruleId)
    {
        _automation.RemoveRule(ruleId);
    }

    public void RemoveRoom(Guid roomId)
    {
        var room = FindRoom(roomId);
        foreach (var device in room.Devices)
        {
            _automation.RemoveRulesForDevice(device.Id);
        }

        room.ClearDevices();
        _rooms.RemoveAll(existing => existing.Id == roomId);
    }

    public void RemoveDevice(Guid roomId, Guid deviceId)
    {
        var room = FindRoom(roomId);
        if (!room.Devices.Any(device => device.Id == deviceId))
        {
            throw new InvalidOperationException("Устройство не найдено в комнате.");
        }

        _automation.RemoveRulesForDevice(deviceId);
        room.RemoveDevice(deviceId);
    }

    private Room FindRoom(Guid roomId)
    {
        return _rooms.FirstOrDefault(room => room.Id == roomId)
            ?? throw new InvalidOperationException("Комната не найдена.");
    }

    private Room? FindRoomContaining(Device device)
    {
        return _rooms.FirstOrDefault(room =>
            room.Devices.Any(existing => existing.Id == device.Id || ReferenceEquals(existing, device)));
    }

    private void EnsureDeviceIsNotInHome(Device device)
    {
        if (FindRoomContaining(device) is not null)
        {
            throw new InvalidOperationException("Устройство уже добавлено в дом.");
        }
    }
}
