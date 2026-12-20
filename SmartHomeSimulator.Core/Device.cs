namespace SmartHomeSimulator.Core;

public abstract class Device
{
    protected Device(string name)
        : this(Guid.NewGuid(), name)
    {
    }

    internal Device(Guid id, string name)
    {
        Name = ValidateName(name);
        Id = id;
    }

    public Guid Id { get; }

    public string Name { get; private set; }

    public void Rename(string name)
    {
        Name = ValidateName(name);
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название не может быть пустым.", nameof(name));
        }

        return name.Trim();
    }
}
