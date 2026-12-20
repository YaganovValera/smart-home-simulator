using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Automation;
using SmartHomeSimulator.Core.Persistence;

namespace SmartHomeSimulator.Tests;

public class DemoHomeTests
{
    [Fact]
    public void DemoFile_RestoresConfigurationAndRunsBothLivingRoomRules()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "examples", "demo-home.json");
        var home = new HomeJsonSerializer().Deserialize(File.ReadAllText(path));

        Assert.Equal("Демонстрационный дом", home.Name);
        Assert.Equal(new[] { "Гостиная", "Спальня", "Кухня" }, home.Rooms.Select(room => room.Name));
        var livingRoom = home.Rooms[0];
        Assert.Equal(4, livingRoom.Devices.Count);
        var light = Assert.Single(livingRoom.Devices.OfType<LightDevice>());
        var air = Assert.Single(livingRoom.Devices.OfType<AirConditionerDevice>());
        var temperature = Assert.Single(livingRoom.Devices.OfType<TemperatureSensor>());
        var motion = Assert.Single(livingRoom.Devices.OfType<MotionSensor>());
        Assert.Equal(("Основное освещение", false, 75), (light.Name, light.IsOn, light.Brightness));
        Assert.Equal(("Кондиционер", false, 23), (air.Name, air.IsOn, air.TargetTemperature));
        Assert.Equal(("Датчик температуры", 22.0), (temperature.Name, temperature.Temperature));
        Assert.Equal(("Датчик движения", false), (motion.Name, motion.IsMotionDetected));
        Assert.Collection(home.Rooms[1].Devices,
            device => Assert.Equal("Прикроватная лампа", Assert.IsType<LightDevice>(device).Name),
            device => Assert.Equal("Датчик движения", Assert.IsType<MotionSensor>(device).Name));
        Assert.Collection(home.Rooms[2].Devices,
            device => Assert.Equal("Освещение", Assert.IsType<LightDevice>(device).Name),
            device => Assert.Equal("Датчик температуры", Assert.IsType<TemperatureSensor>(device).Name));

        Assert.Equal(2, home.Automation.Rules.Count);
        var lightingRule = Assert.Single(home.Automation.Rules.OfType<MotionRule>());
        var coolingRule = Assert.Single(home.Automation.Rules.OfType<TemperatureRule>());
        Assert.Equal("Автоматическое освещение", lightingRule.Name);
        Assert.Equal("Автоматическое охлаждение", coolingRule.Name);
        Assert.All(home.Automation.Rules, rule =>
        {
            Assert.True(rule.IsEnabled);
            Assert.Equal(AutomationAction.TurnOn, rule.Action);
        });
        Assert.Same(motion, lightingRule.Source);
        Assert.Same(light, lightingRule.Target);
        Assert.True(lightingRule.ExpectedMotionState);
        Assert.Same(temperature, coolingRule.Source);
        Assert.Same(air, coolingRule.Target);
        Assert.Equal(26.0, coolingRule.Threshold);
        Assert.Equal(TemperatureComparison.GreaterThan, coolingRule.Comparison);

        var executedRules = new List<Guid>();
        home.Automation.RuleExecuted += (_, args) => executedRules.Add(args.Rule.Id);
        motion.SetMotionDetected(true);
        Assert.True(light.IsOn);
        Assert.False(air.IsOn);

        temperature.SetTemperature(26);
        Assert.False(air.IsOn);
        temperature.SetTemperature(26.5);
        Assert.True(air.IsOn);
        Assert.Equal(new[] { lightingRule.Id, coolingRule.Id }, executedRules);
    }
}
