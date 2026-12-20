using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.Tests;

public class TemperatureRuleTests
{
    [Fact]
    public void GreaterThan_CrossingUpward_TurnsTargetOnOnce()
    {
        var sensor = new TemperatureSensor("Датчик");
        var light = new LightDevice("Лампа");
        var executed = new List<AutomationRule>();
        var engine = CreateEngine(executed);
        engine.AddRule(CreateGreaterThanRule(sensor, light));

        sensor.SetTemperature(26);
        Assert.Empty(executed);
        Assert.False(light.IsOn);

        sensor.SetTemperature(27);
        Assert.Single(executed);
        Assert.True(light.IsOn);

        sensor.SetTemperature(28);
        Assert.Single(executed);
        Assert.True(light.IsOn);

        sensor.SetTemperature(25);
        Assert.Single(executed);
        Assert.True(light.IsOn);

        sensor.SetTemperature(27);
        Assert.Single(executed);
        Assert.True(light.IsOn);
        Assert.Equal(27, sensor.Temperature);
    }

    [Fact]
    public void GreaterThan_CrossingAgainAfterTargetIsTurnedOff_ExecutesAgain()
    {
        var sensor = new TemperatureSensor("Датчик");
        var light = new LightDevice("Лампа");
        var executed = new List<AutomationRule>();
        var engine = CreateEngine(executed);
        engine.AddRule(CreateGreaterThanRule(sensor, light));

        sensor.SetTemperature(27);
        light.TurnOff();
        sensor.SetTemperature(25);
        sensor.SetTemperature(27);

        Assert.Equal(2, executed.Count);
        Assert.True(light.IsOn);
    }

    [Fact]
    public void LessThan_CrossingDownward_TurnsTargetOnOnlyOnCrossing()
    {
        var sensor = new TemperatureSensor("Датчик");
        var light = new LightDevice("Лампа");
        var executed = new List<AutomationRule>();
        var engine = CreateEngine(executed);
        engine.AddRule(CreateLessThanRule(sensor, light));

        sensor.SetTemperature(30);
        sensor.SetTemperature(26);
        Assert.Empty(executed);
        Assert.False(light.IsOn);

        sensor.SetTemperature(25);
        Assert.Single(executed);
        Assert.True(light.IsOn);

        sensor.SetTemperature(24);
        Assert.Single(executed);

        sensor.SetTemperature(28);
        sensor.SetTemperature(25);
        Assert.Single(executed);
        Assert.True(light.IsOn);
    }

    [Fact]
    public void LessThan_CrossingAgainAfterTargetIsTurnedOff_ExecutesAgain()
    {
        var sensor = new TemperatureSensor("Датчик");
        var light = new LightDevice("Лампа");
        var executed = new List<AutomationRule>();
        var engine = CreateEngine(executed);
        engine.AddRule(CreateLessThanRule(sensor, light));

        sensor.SetTemperature(30);
        sensor.SetTemperature(25);
        light.TurnOff();
        sensor.SetTemperature(28);
        sensor.SetTemperature(25);

        Assert.Equal(2, executed.Count);
        Assert.True(light.IsOn);
    }

    [Theory]
    [InlineData(-20.1)]
    [InlineData(50.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Constructor_InvalidThreshold_ThrowsAndLeavesSensorUnchanged(double threshold)
    {
        var sensor = new TemperatureSensor("Датчик");
        var light = new LightDevice("Лампа");

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new TemperatureRule(
                "Правило",
                sensor,
                threshold,
                TemperatureComparison.GreaterThan,
                light,
                AutomationAction.TurnOn));

        Assert.Equal(22.0, sensor.Temperature);
        Assert.False(light.IsOn);
    }

    [Theory]
    [InlineData(-20)]
    [InlineData(50)]
    public void Constructor_BoundaryThreshold_IsAccepted(double threshold)
    {
        var rule = new TemperatureRule(
            "  Правило  ",
            new TemperatureSensor("Датчик"),
            threshold,
            TemperatureComparison.GreaterThan,
            new LightDevice("Лампа"),
            AutomationAction.TurnOn);

        Assert.Equal(threshold, rule.Threshold);
        Assert.Equal("Правило", rule.Name);
        Assert.True(rule.IsEnabled);
    }

    private static TemperatureRule CreateGreaterThanRule(TemperatureSensor sensor, LightDevice light)
    {
        return new TemperatureRule(
            "Охлаждение",
            sensor,
            26,
            TemperatureComparison.GreaterThan,
            light,
            AutomationAction.TurnOn);
    }

    private static TemperatureRule CreateLessThanRule(TemperatureSensor sensor, LightDevice light)
    {
        return new TemperatureRule(
            "Нагрев",
            sensor,
            26,
            TemperatureComparison.LessThan,
            light,
            AutomationAction.TurnOn);
    }

    private static AutomationEngine CreateEngine(List<AutomationRule> executed)
    {
        var engine = new AutomationEngine();
        engine.RuleExecuted += (_, args) => executed.Add(args.Rule);
        return engine;
    }
}
