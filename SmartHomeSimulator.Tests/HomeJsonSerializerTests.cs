using System.Text.Json;
using System.Text.Json.Nodes;
using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Automation;
using SmartHomeSimulator.Core.Persistence;

namespace SmartHomeSimulator.Tests;

public class HomeJsonSerializerTests
{
    private readonly HomeJsonSerializer _serializer = new();

    [Fact]
    public void EmptyHome_RoundTrips()
    {
        var home = new SmartHome("Мой дом");
        var json = _serializer.Serialize(home);
        var restored = _serializer.Deserialize(json);

        Assert.Equal(1, JsonNode.Parse(json)!["SchemaVersion"]!.GetValue<int>());
        Assert.Equal(home.Id, restored.Id);
        Assert.Equal(home.Name, restored.Name);
        Assert.Empty(restored.Rooms);
        Assert.Empty(restored.Automation.Rules);
    }

    [Fact]
    public void ConfiguredHome_RoundTripsAllObjectsAndStatesWithoutExecutingRules()
    {
        var home = CreateConfiguredHome();
        var originalRoom = Assert.Single(home.Rooms);

        var restored = _serializer.Deserialize(_serializer.Serialize(home));

        var room = Assert.Single(restored.Rooms);
        Assert.Equal(home.Id, restored.Id);
        Assert.Equal(home.Name, restored.Name);
        Assert.Equal(originalRoom.Id, room.Id);
        Assert.Equal(originalRoom.Name, room.Name);
        Assert.Equal(originalRoom.Devices.Select(device => (device.Id, device.Name)),
            room.Devices.Select(device => (device.Id, device.Name)));
        var light = Assert.Single(room.Devices.OfType<LightDevice>());
        var air = Assert.Single(room.Devices.OfType<AirConditionerDevice>());
        var temperature = Assert.Single(room.Devices.OfType<TemperatureSensor>());
        var motion = Assert.Single(room.Devices.OfType<MotionSensor>());
        Assert.False(light.IsOn);
        Assert.Equal(64, light.Brightness);
        Assert.True(air.IsOn);
        Assert.Equal(26, air.TargetTemperature);
        Assert.Equal(30.5, temperature.Temperature);
        Assert.True(motion.IsMotionDetected);

        Assert.Equal(home.Automation.Rules.Select(rule => (rule.Id, rule.Name, rule.IsEnabled, rule.Action)),
            restored.Automation.Rules.Select(rule => (rule.Id, rule.Name, rule.IsEnabled, rule.Action)));
        var temperatureRule = Assert.Single(restored.Automation.Rules.OfType<TemperatureRule>());
        Assert.Equal(25.5, temperatureRule.Threshold);
        Assert.Equal(TemperatureComparison.GreaterThan, temperatureRule.Comparison);
        Assert.Same(temperature, temperatureRule.Source);
        Assert.Same(light, temperatureRule.Target);
        Assert.True(temperatureRule.IsEnabled);
        var motionRule = Assert.Single(restored.Automation.Rules.OfType<MotionRule>());
        Assert.True(motionRule.ExpectedMotionState);
        Assert.Same(motion, motionRule.Source);
        Assert.Same(air, motionRule.Target);
        Assert.False(motionRule.IsEnabled);

        temperature.SetTemperature(25);
        temperature.SetTemperature(26);
        motion.SetMotionDetected(false);
        motion.SetMotionDetected(true);
        Assert.True(light.IsOn);
        Assert.True(air.IsOn);

        motionRule.Enable();
        motion.SetMotionDetected(false);
        motion.SetMotionDetected(true);
        Assert.False(air.IsOn);
    }

    [Fact]
    public void LoadedRulesSharingASensor_ExecuteOnceAndDisconnectOnRemoval()
    {
        var home = CreateConfiguredHome();
        var room = Assert.Single(home.Rooms);
        var sensor = Assert.Single(room.Devices.OfType<TemperatureSensor>());
        var air = Assert.Single(room.Devices.OfType<AirConditionerDevice>());
        home.AddRule(new TemperatureRule(
            "Охлаждение", sensor, 27, TemperatureComparison.GreaterThan, air, AutomationAction.TurnOff));
        var restored = _serializer.Deserialize(_serializer.Serialize(home));
        var restoredRoom = Assert.Single(restored.Rooms);
        var restoredSensor = Assert.Single(restoredRoom.Devices.OfType<TemperatureSensor>());
        var executions = new List<Guid>();
        restored.Automation.RuleExecuted += (_, args) =>
        {
            executions.Add(args.Rule.Id);
            // Reset the target so a second subscription to the same rule would also execute.
            if (args.Rule.Action == AutomationAction.TurnOn)
            {
                args.Rule.Target.TurnOff();
            }
            else
            {
                args.Rule.Target.TurnOn();
            }
        };

        restoredSensor.SetTemperature(24);
        restoredSensor.SetTemperature(28);

        Assert.Equal(restored.Automation.Rules.OfType<TemperatureRule>().Select(rule => rule.Id), executions);
        executions.Clear();
        restored.RemoveDevice(restoredRoom.Id, restoredSensor.Id);
        restoredSensor.SetTemperature(24);
        restoredSensor.SetTemperature(28);
        Assert.Empty(executions);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{}")]
    public void InvalidJson_IsRejected(string json)
    {
        Assert.Throws<JsonException>(() => _serializer.Deserialize(json));
    }

    [Theory]
    [InlineData("version")]
    [InlineData("missing version")]
    [InlineData("missing state")]
    [InlineData("missing condition")]
    [InlineData("missing enabled")]
    [InlineData("null rooms")]
    [InlineData("null device")]
    [InlineData("unknown device type")]
    [InlineData("unknown rule type")]
    [InlineData("unknown action")]
    [InlineData("numeric action")]
    [InlineData("numeric string action")]
    [InlineData("unknown comparison")]
    [InlineData("duplicate id")]
    [InlineData("empty id")]
    [InlineData("invalid name")]
    [InlineData("invalid brightness")]
    [InlineData("invalid target temperature")]
    [InlineData("invalid temperature")]
    [InlineData("invalid motion")]
    [InlineData("invalid threshold")]
    [InlineData("missing source")]
    [InlineData("missing target")]
    [InlineData("incompatible source")]
    [InlineData("incompatible target")]
    [InlineData("conflicting rule")]
    public void InvalidConfiguration_IsRejected(string defect)
    {
        var data = JsonNode.Parse(_serializer.Serialize(CreateConfiguredHome()))!.AsObject();
        var room = data["Rooms"]![0]!.AsObject();
        var devices = room["Devices"]!.AsArray();
        var rules = data["Rules"]!.AsArray();
        var temperatureRule = rules[0]!.AsObject();
        var motionRule = rules[1]!.AsObject();

        switch (defect)
        {
            case "version": data["SchemaVersion"] = 2; break;
            case "missing version": data.Remove("SchemaVersion"); break;
            case "missing state": devices[0]!.AsObject().Remove("IsOn"); break;
            case "missing condition": motionRule.Remove("ExpectedMotionState"); break;
            case "missing enabled": motionRule.Remove("IsEnabled"); break;
            case "null rooms": data["Rooms"] = null; break;
            case "null device": devices[0] = null; break;
            case "unknown device type": devices[0]!["Type"] = "Unknown"; break;
            case "unknown rule type": temperatureRule["Type"] = "Unknown"; break;
            case "unknown action": temperatureRule["Action"] = "Unknown"; break;
            case "numeric action": temperatureRule["Action"] = 0; break;
            case "numeric string action": temperatureRule["Action"] = "0"; break;
            case "unknown comparison": temperatureRule["Comparison"] = "Unknown"; break;
            case "duplicate id": room["Id"] = devices[0]!["Id"]!.DeepClone(); break;
            case "empty id": data["Id"] = Guid.Empty; break;
            case "invalid name": devices[0]!["Name"] = " "; break;
            case "invalid brightness": devices[0]!["Brightness"] = 101; break;
            case "invalid target temperature": devices[1]!["TargetTemperature"] = 15; break;
            case "invalid temperature": devices[2]!["Temperature"] = 51; break;
            case "invalid motion": devices[3]!["IsMotionDetected"] = "yes"; break;
            case "invalid threshold": temperatureRule["Threshold"] = 51; break;
            case "missing source": temperatureRule["SourceId"] = Guid.NewGuid(); break;
            case "missing target": motionRule["TargetId"] = Guid.NewGuid(); break;
            case "incompatible source": temperatureRule["SourceId"] = devices[3]!["Id"]!.DeepClone(); break;
            case "incompatible target": motionRule["TargetId"] = devices[2]!["Id"]!.DeepClone(); break;
            case "conflicting rule":
                var otherRule = temperatureRule.DeepClone();
                otherRule["Id"] = Guid.NewGuid();
                otherRule["Action"] = nameof(AutomationAction.TurnOff);
                rules.Add(otherRule);
                break;
            default: throw new ArgumentOutOfRangeException(nameof(defect));
        }

        Assert.Throws<JsonException>(() => _serializer.Deserialize(data.ToJsonString()));
    }

    private static SmartHome CreateConfiguredHome()
    {
        var home = new SmartHome("Мой дом");
        var room = new Room("Кабинет");
        var light = new LightDevice("Лампа");
        var air = new AirConditionerDevice("Кондиционер");
        var temperature = new TemperatureSensor("Температура");
        var motion = new MotionSensor("Движение");
        light.SetBrightness(64);
        air.SetTargetTemperature(26);
        air.TurnOn();
        temperature.SetTemperature(30.5);
        motion.SetMotionDetected(true);
        home.AddRoom(room);
        home.AddDevice(room.Id, light);
        home.AddDevice(room.Id, air);
        home.AddDevice(room.Id, temperature);
        home.AddDevice(room.Id, motion);
        home.AddRule(new TemperatureRule(
            "Освещение", temperature, 25.5, TemperatureComparison.GreaterThan, light, AutomationAction.TurnOn));
        var motionRule = new MotionRule("Отключение", motion, true, air, AutomationAction.TurnOff);
        motionRule.Disable();
        home.AddRule(motionRule);
        return home;
    }
}
