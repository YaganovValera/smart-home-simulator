using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.Tests;

public class SmartHomeIntegrityTests
{
    [Fact]
    public void AddRoom_SameRoomTwice_ThrowsAndKeepsSingleRoom()
    {
        var home = new SmartHome("Дом");
        var room = new Room("Гостиная");
        home.AddRoom(room);

        Assert.Throws<InvalidOperationException>(() => home.AddRoom(room));
        Assert.Same(room, Assert.Single(home.Rooms));
    }

    [Fact]
    public void AddDevice_SameDeviceTwice_Throws()
    {
        var home = new SmartHome("Дом");
        var room = new Room("Гостиная");
        var light = new LightDevice("Лампа");
        home.AddRoom(room);
        home.AddDevice(room.Id, light);

        Assert.Throws<InvalidOperationException>(() => home.AddDevice(room.Id, light));
        Assert.Same(light, Assert.Single(room.Devices));
    }

    [Fact]
    public void AddDevice_DeviceAlreadyInAnotherRoom_Throws()
    {
        var home = new SmartHome("Дом");
        var firstRoom = new Room("Гостиная");
        var secondRoom = new Room("Спальня");
        var light = new LightDevice("Лампа");
        home.AddRoom(firstRoom);
        home.AddRoom(secondRoom);
        home.AddDevice(firstRoom.Id, light);

        Assert.Throws<InvalidOperationException>(() => home.AddDevice(secondRoom.Id, light));
        Assert.Same(light, Assert.Single(firstRoom.Devices));
        Assert.Empty(secondRoom.Devices);
    }

    [Fact]
    public void AddRule_SourceOrTargetOutsideHome_Throws()
    {
        var home = new SmartHome("Дом");
        var room = new Room("Гостиная");
        var sensor = new MotionSensor("Датчик");
        var light = new LightDevice("Лампа");
        var foreignSensor = new MotionSensor("Чужой датчик");
        var foreignLight = new LightDevice("Чужая лампа");
        home.AddRoom(room);
        home.AddDevice(room.Id, sensor);
        home.AddDevice(room.Id, light);

        Assert.Throws<InvalidOperationException>(() => home.AddRule(
            new MotionRule("Чужой источник", foreignSensor, true, light, AutomationAction.TurnOn)));
        Assert.Throws<InvalidOperationException>(() => home.AddRule(
            new MotionRule("Чужая цель", sensor, true, foreignLight, AutomationAction.TurnOn)));
        Assert.Empty(home.Automation.Rules);
    }

    [Fact]
    public void AddRule_SourceAndTargetInDifferentRooms_Throws()
    {
        var home = new SmartHome("Дом");
        var livingRoom = new Room("Гостиная");
        var bedroom = new Room("Спальня");
        var sensor = new MotionSensor("Датчик");
        var light = new LightDevice("Лампа");
        home.AddRoom(livingRoom);
        home.AddRoom(bedroom);
        home.AddDevice(livingRoom.Id, sensor);
        home.AddDevice(bedroom.Id, light);

        Assert.Throws<InvalidOperationException>(() => home.AddRule(
            new MotionRule("Освещение", sensor, true, light, AutomationAction.TurnOn)));
        Assert.Empty(home.Automation.Rules);
        sensor.SetMotionDetected(true);
        Assert.False(light.IsOn);
    }
}
