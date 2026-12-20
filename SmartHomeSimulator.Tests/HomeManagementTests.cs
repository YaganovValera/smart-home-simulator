using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.Tests;

public class HomeManagementTests
{
    [Fact]
    public void Rename_UpdatesNamesAndPreservesIdentityStateAndRules()
    {
        var (home, room, sensor, light) = CreateHome();
        var roomId = room.Id;
        var lightId = light.Id;
        var sensorId = sensor.Id;
        light.SetBrightness(75);
        sensor.SetMotionDetected(true);
        var rule = AddMotionRule(home, sensor, light);

        room.Rename("  Кабинет  ");
        light.Rename("  Свет  ");
        sensor.Rename("  Свет  ");

        Assert.Equal("Кабинет", room.Name);
        Assert.Equal("Свет", light.Name);
        Assert.Equal("Свет", sensor.Name);
        Assert.Equal(roomId, room.Id);
        Assert.Equal(lightId, light.Id);
        Assert.Equal(sensorId, sensor.Id);
        Assert.Equal(75, light.Brightness);
        Assert.True(sensor.IsMotionDetected);
        Assert.Same(room, Assert.Single(home.Rooms));
        Assert.Contains(light, room.Devices);
        Assert.Contains(sensor, room.Devices);
        Assert.Same(rule, Assert.Single(home.Automation.Rules));
        Assert.False(light.IsOn);

        sensor.SetMotionDetected(false);
        sensor.SetMotionDetected(true);

        Assert.True(light.IsOn);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public void Rename_InvalidNamePreservesPreviousName(string? name)
    {
        var (_, room, _, light) = CreateHome();

        Assert.Throws<ArgumentException>(() => room.Rename(name!));
        Assert.Throws<ArgumentException>(() => light.Rename(name!));

        Assert.Equal("Комната", room.Name);
        Assert.Equal("Лампа", light.Name);
    }

    [Fact]
    public void RemoveDevice_WithoutRules_RemovesOnlyTheRequestedDevice()
    {
        var (home, room, sensor, light) = CreateHome();

        home.RemoveDevice(room.Id, light.Id);

        Assert.Same(room, Assert.Single(home.Rooms));
        Assert.Same(sensor, Assert.Single(room.Devices));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RemoveDevice_RemovesRulesAndDisconnectsTheSensor(bool removeSource)
    {
        var (home, room, sensor, light) = CreateHome();
        AddMotionRule(home, sensor, light);

        home.RemoveDevice(room.Id, removeSource ? sensor.Id : light.Id);
        sensor.SetMotionDetected(true);

        Assert.Empty(home.Automation.Rules);
        Assert.False(light.IsOn);
        Assert.Same(removeSource ? (Device)light : sensor, Assert.Single(room.Devices));
    }

    [Fact]
    public void RemoveDevice_RemovesDisabledRules()
    {
        var (home, room, sensor, light) = CreateHome();
        var rule = AddMotionRule(home, sensor, light);
        rule.Disable();

        home.RemoveDevice(room.Id, sensor.Id);

        Assert.Empty(home.Automation.Rules);
        rule.Enable();
        sensor.SetMotionDetected(true);
        Assert.False(light.IsOn);
    }

    [Fact]
    public void RemoveRoom_ClearsDevicesAndRelatedRulesButKeepsOtherRoomsAndRules()
    {
        var (home, room, sensor, light) = CreateHome();
        var secondRoom = new Room("Вторая комната");
        var secondSensor = new MotionSensor("Второй датчик");
        var secondLight = new LightDevice("Вторая лампа");
        secondRoom.AddDevice(secondSensor);
        secondRoom.AddDevice(secondLight);
        home.AddRoom(secondRoom);
        AddMotionRule(home, sensor, light);
        AddMotionRule(home, secondSensor, light);
        var unrelatedRule = AddMotionRule(home, secondSensor, secondLight);

        home.RemoveRoom(room.Id);
        sensor.SetMotionDetected(true);
        secondSensor.SetMotionDetected(true);

        Assert.Empty(room.Devices);
        Assert.Same(secondRoom, Assert.Single(home.Rooms));
        Assert.Equal(2, secondRoom.Devices.Count);
        Assert.Same(unrelatedRule, Assert.Single(home.Automation.Rules));
        Assert.False(light.IsOn);
        Assert.True(secondLight.IsOn);
    }

    [Fact]
    public void Removal_RejectsUnknownIdentifiersWithoutChangingData()
    {
        var (home, room, sensor, light) = CreateHome();
        var otherRoom = new Room("Другая комната");
        home.AddRoom(otherRoom);
        var rule = AddMotionRule(home, sensor, light);

        Assert.Throws<InvalidOperationException>(() => home.RemoveRoom(Guid.NewGuid()));
        Assert.Throws<InvalidOperationException>(() => home.RemoveDevice(Guid.NewGuid(), sensor.Id));
        Assert.Throws<InvalidOperationException>(() => home.RemoveDevice(room.Id, Guid.NewGuid()));
        Assert.Throws<InvalidOperationException>(() => home.RemoveDevice(otherRoom.Id, sensor.Id));

        Assert.Equal(2, home.Rooms.Count);
        Assert.Contains(sensor, room.Devices);
        Assert.Contains(light, room.Devices);
        Assert.Empty(otherRoom.Devices);
        Assert.Same(rule, Assert.Single(home.Automation.Rules));
        sensor.SetMotionDetected(true);
        Assert.True(light.IsOn);
    }

    private static (SmartHome Home, Room Room, MotionSensor Sensor, LightDevice Light) CreateHome()
    {
        var home = new SmartHome("Дом");
        var room = new Room("Комната");
        var sensor = new MotionSensor("Датчик");
        var light = new LightDevice("Лампа");
        room.AddDevice(sensor);
        room.AddDevice(light);
        home.AddRoom(room);
        return (home, room, sensor, light);
    }

    private static MotionRule AddMotionRule(SmartHome home, MotionSensor sensor, LightDevice light)
    {
        var rule = new MotionRule("Освещение", sensor, true, light, AutomationAction.TurnOn);
        home.Automation.AddRule(rule);
        return rule;
    }
}
