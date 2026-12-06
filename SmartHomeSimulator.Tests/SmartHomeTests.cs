using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.Tests;

public class SmartHomeTests
{
    [Fact]
    public void AddRoom_AddsRoomToCollection()
    {
        var home = new SmartHome("Дом");
        var room = new Room("Гостиная");

        home.AddRoom(room);

        Assert.Single(home.Rooms);
        Assert.Same(room, home.Rooms[0]);
    }

    [Fact]
    public void AddRoom_Null_ThrowsArgumentNullException()
    {
        var home = new SmartHome("Дом");

        Assert.Throws<ArgumentNullException>(() => home.AddRoom(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_EmptyName_ThrowsArgumentException(string? name)
    {
        Assert.Throws<ArgumentException>(() => new SmartHome(name!));
    }
}
