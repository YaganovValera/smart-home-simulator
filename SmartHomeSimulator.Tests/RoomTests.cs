using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.Tests;

public class RoomTests
{
    [Fact]
    public void AddDevice_AddsDeviceToCollection()
    {
        var room = new Room("Кухня");
        var light = new LightDevice("Потолочная лампа");

        room.AddDevice(light);

        Assert.Single(room.Devices);
        Assert.Same(light, room.Devices[0]);
    }

    [Fact]
    public void AddDevice_Null_ThrowsArgumentNullException()
    {
        var room = new Room("Кухня");

        Assert.Throws<ArgumentNullException>(() => room.AddDevice(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_EmptyName_ThrowsArgumentException(string? name)
    {
        Assert.Throws<ArgumentException>(() => new Room(name!));
    }
}
