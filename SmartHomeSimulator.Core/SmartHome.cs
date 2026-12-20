using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.Core;

public class SmartHome
{
    private readonly List<Room> _rooms = [];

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

    public AutomationEngine Automation { get; } = new();

    public void AddRoom(Room room)
    {
        ArgumentNullException.ThrowIfNull(room);
        _rooms.Add(room);
    }

    public void RemoveRoom(Guid roomId)
    {
        var room = FindRoom(roomId);
        foreach (var device in room.Devices)
        {
            Automation.RemoveRulesForDevice(device.Id);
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

        Automation.RemoveRulesForDevice(deviceId);
        room.RemoveDevice(deviceId);
    }

    private Room FindRoom(Guid roomId)
    {
        return _rooms.FirstOrDefault(room => room.Id == roomId)
            ?? throw new InvalidOperationException("Комната не найдена.");
    }
}
