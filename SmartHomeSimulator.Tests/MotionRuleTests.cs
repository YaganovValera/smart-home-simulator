using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.Tests;

public class MotionRuleTests
{
    [Fact]
    public void MotionDetected_TurnsTargetOn()
    {
        var sensor = new MotionSensor("Датчик");
        var light = new LightDevice("Лампа");
        var executed = 0;
        var engine = new AutomationEngine();
        engine.RuleExecuted += (_, _) => executed++;
        engine.AddRule(new MotionRule(
            "  Освещение  ",
            sensor,
            true,
            light,
            AutomationAction.TurnOn));

        Assert.Equal(0, executed);
        Assert.False(light.IsOn);

        sensor.SetMotionDetected(true);

        Assert.Equal(1, executed);
        Assert.True(light.IsOn);
        Assert.True(sensor.IsMotionDetected);
    }

    [Fact]
    public void MotionCleared_TurnsTargetOff()
    {
        var sensor = new MotionSensor("Датчик");
        var light = new LightDevice("Лампа");
        light.TurnOn();
        var executed = 0;
        var engine = new AutomationEngine();
        engine.RuleExecuted += (_, _) => executed++;
        engine.AddRule(new MotionRule(
            "Освещение",
            sensor,
            false,
            light,
            AutomationAction.TurnOff));

        sensor.SetMotionDetected(true);
        Assert.Equal(0, executed);
        Assert.True(light.IsOn);

        sensor.SetMotionDetected(false);

        Assert.Equal(1, executed);
        Assert.False(light.IsOn);
    }

    [Fact]
    public void UnexpectedMotionState_DoesNotExecute()
    {
        var sensor = new MotionSensor("Датчик");
        var light = new LightDevice("Лампа");
        var executed = 0;
        var engine = new AutomationEngine();
        engine.RuleExecuted += (_, _) => executed++;
        engine.AddRule(new MotionRule(
            "Освещение",
            sensor,
            true,
            light,
            AutomationAction.TurnOn));

        sensor.SetMotionDetected(true);
        sensor.SetMotionDetected(false);

        Assert.Equal(1, executed);
        Assert.True(light.IsOn);
    }

    [Fact]
    public void Constructor_RequiresNameSourceAndTarget()
    {
        var sensor = new MotionSensor("Датчик");
        var light = new LightDevice("Лампа");

        Assert.Throws<ArgumentException>(() =>
            new MotionRule("   ", sensor, true, light, AutomationAction.TurnOn));
        Assert.Throws<ArgumentNullException>(() =>
            new MotionRule("Освещение", null!, true, light, AutomationAction.TurnOn));
        Assert.Throws<ArgumentNullException>(() =>
            new MotionRule("Освещение", sensor, true, null!, AutomationAction.TurnOn));
    }
}
