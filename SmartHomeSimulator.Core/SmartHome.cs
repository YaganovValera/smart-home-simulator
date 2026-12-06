namespace SmartHomeSimulator.Core;

public class SmartHome
{
    private readonly List<Room> _rooms = [];

    public SmartHome(string name)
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

    public IReadOnlyList<Room> Rooms => _rooms.AsReadOnly();

    public void AddRoom(Room room)
    {
        ArgumentNullException.ThrowIfNull(room);
        _rooms.Add(room);
    }
}
