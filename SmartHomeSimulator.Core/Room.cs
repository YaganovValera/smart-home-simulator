namespace SmartHomeSimulator.Core;

public class Room
{
    private readonly List<Device> _devices = [];

    public Room(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название не может быть пустым.", nameof(name));
        }

        Name = name.Trim();
        Id = Guid.NewGuid();
    }

    public Guid Id { get; }

    public string Name { get; }

    public IReadOnlyList<Device> Devices => _devices.AsReadOnly();

    public void AddDevice(Device device)
    {
        ArgumentNullException.ThrowIfNull(device);
        _devices.Add(device);
    }
}
