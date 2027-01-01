using System.ComponentModel;

namespace SmartHomeSimulator.Core;

public class Room : INotifyPropertyChanged
{
    private readonly List<Device> _devices = [];

    public Room(string name)
        : this(Guid.NewGuid(), name)
    {
    }

    internal Room(Guid id, string name)
    {
        Name = ValidateName(name);
        Id = id;
    }

    public Guid Id { get; }

    public string Name { get; private set; }

    public IReadOnlyList<Device> Devices => _devices.AsReadOnly();

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Rename(string name)
    {
        var validatedName = ValidateName(name);
        if (Name == validatedName)
        {
            return;
        }

        Name = validatedName;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название не может быть пустым.", nameof(name));
        }

        return name.Trim();
    }

    internal void AddDevice(Device device)
    {
        ArgumentNullException.ThrowIfNull(device);
        if (_devices.Any(existing => existing.Id == device.Id || ReferenceEquals(existing, device)))
        {
            throw new InvalidOperationException("Устройство уже добавлено в комнату.");
        }

        _devices.Add(device);
    }

    internal void RemoveDevice(Guid deviceId)
    {
        _devices.RemoveAll(device => device.Id == deviceId);
    }

    internal void ClearDevices()
    {
        _devices.Clear();
    }
}
