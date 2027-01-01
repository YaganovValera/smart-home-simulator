using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.Tests;

public class RoomTests
{
    [Fact]
    public void AddDevice_AddsDeviceToCollection()
    {
        var home = new SmartHome("Дом");
        var room = new Room("Кухня");
        var light = new LightDevice("Потолочная лампа");
        home.AddRoom(room);

        home.AddDevice(room.Id, light);

        Assert.Single(room.Devices);
        Assert.Same(light, room.Devices[0]);
    }

    [Fact]
    public void AddDevice_Null_ThrowsArgumentNullException()
    {
        var home = new SmartHome("Дом");
        var room = new Room("Кухня");
        home.AddRoom(room);

        Assert.Throws<ArgumentNullException>(() => home.AddDevice(room.Id, null!));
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
