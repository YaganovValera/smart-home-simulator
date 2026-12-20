using System.Reflection;
using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.Tests;

public class AutomationEngineTests
{
    [Fact]
    public void AddAndRemoveRule_UpdatesCollectionAndDetachesHandlers()
    {
        var sensor = new TemperatureSensor("Датчик");
        var light = new LightDevice("Лампа");
        var engine = new AutomationEngine();
        var rule = CreateTemperatureRule(sensor, light, AutomationAction.TurnOn);

        engine.AddRule(rule);

        Assert.Single(engine.Rules);
        Assert.Same(rule, engine.Rules[0]);
        Assert.Equal(1, CountHandlers(sensor, "TemperatureChanged"));

        engine.RemoveRule(rule.Id);

        Assert.Empty(engine.Rules);
        Assert.Equal(0, CountHandlers(sensor, "TemperatureChanged"));
    }

    [Fact]
    public void AddRule_Null_ThrowsArgumentNullException()
    {
        var engine = new AutomationEngine();

        Assert.Throws<ArgumentNullException>(() => engine.AddRule(null!));
        Assert.Empty(engine.Rules);
    }

    [Fact]
    public void AddRule_SameRuleTwice_ThrowsAndKeepsSingleSubscription()
    {
        var sensor = new TemperatureSensor("Датчик");
        var light = new LightDevice("Лампа");
        var engine = new AutomationEngine();
        var rule = CreateTemperatureRule(sensor, light, AutomationAction.TurnOn);
        engine.AddRule(rule);

        Assert.Throws<InvalidOperationException>(() => engine.AddRule(rule));

        Assert.Single(engine.Rules);
        Assert.Equal(1, CountHandlers(sensor, "TemperatureChanged"));
    }

    [Theory]
    [InlineData(AutomationAction.TurnOn)]
    [InlineData(AutomationAction.TurnOff)]
    public void AddRule_DuplicateOrOppositeActionForSameCondition_Throws(AutomationAction action)
    {
        var sensor = new TemperatureSensor("Датчик");
        var light = new LightDevice("Лампа");
        var engine = new AutomationEngine();
        engine.AddRule(CreateTemperatureRule(sensor, light, AutomationAction.TurnOn));

        var conflict = new TemperatureRule(
            "Конфликт",
            sensor,
            26,
            TemperatureComparison.GreaterThan,
            light,
            action);

        Assert.Throws<InvalidOperationException>(() => engine.AddRule(conflict));
        Assert.Single(engine.Rules);
        Assert.Equal(1, CountHandlers(sensor, "TemperatureChanged"));
        Assert.False(light.IsOn);
    }

    [Fact]
    public void AddRule_DifferentConditionsForSameTarget_AreBothRegistered()
    {
        var sensor = new MotionSensor("Датчик");
        var light = new LightDevice("Лампа");
        var engine = new AutomationEngine();

        engine.AddRule(new MotionRule("Включить", sensor, true, light, AutomationAction.TurnOn));
        engine.AddRule(new MotionRule("Выключить", sensor, false, light, AutomationAction.TurnOff));

        Assert.Equal(2, engine.Rules.Count);
        Assert.Equal(2, CountHandlers(sensor, "MotionChanged"));
    }

    [Fact]
    public void DisabledRule_DoesNotExecuteUntilEnabledAgain()
    {
        var sensor = new TemperatureSensor("Датчик");
        var light = new LightDevice("Лампа");
        var executed = 0;
        var engine = new AutomationEngine();
        engine.RuleExecuted += (_, _) => executed++;
        var rule = CreateTemperatureRule(sensor, light, AutomationAction.TurnOn);
        engine.AddRule(rule);

        rule.Disable();
        sensor.SetTemperature(27);
        Assert.Equal(0, executed);
        Assert.False(light.IsOn);

        rule.Enable();
        sensor.SetTemperature(22);
        sensor.SetTemperature(27);

        Assert.Equal(1, executed);
        Assert.True(light.IsOn);
        Assert.Equal(1, CountHandlers(sensor, "TemperatureChanged"));
    }

    [Fact]
    public void RemovedRule_DoesNotReactToLaterSensorChanges()
    {
        var sensor = new TemperatureSensor("Датчик");
        var light = new LightDevice("Лампа");
        var executed = 0;
        var engine = new AutomationEngine();
        engine.RuleExecuted += (_, _) => executed++;
        var rule = CreateTemperatureRule(sensor, light, AutomationAction.TurnOn);
        engine.AddRule(rule);
        engine.RemoveRule(rule.Id);

        sensor.SetTemperature(30);

        Assert.Equal(0, executed);
        Assert.False(light.IsOn);
        Assert.Equal(0, CountHandlers(sensor, "TemperatureChanged"));
    }

    [Fact]
    public void SeveralRules_OnOneSensor_ExecuteIndependently()
    {
        var sensor = new TemperatureSensor("Датчик");
        var light = new LightDevice("Лампа");
        var airConditioner = new AirConditionerDevice("Кондиционер");
        var executed = new List<AutomationRule>();
        var engine = new AutomationEngine();
        engine.RuleExecuted += (_, args) => executed.Add(args.Rule);
        var lightRule = CreateTemperatureRule(sensor, light, AutomationAction.TurnOn);
        var airRule = new TemperatureRule(
            "Охлаждение",
            sensor,
            26,
            TemperatureComparison.GreaterThan,
            airConditioner,
            AutomationAction.TurnOn);
        engine.AddRule(lightRule);
        engine.AddRule(airRule);

        sensor.SetTemperature(27);

        Assert.Equal(2, executed.Count);
        Assert.Contains(lightRule, executed);
        Assert.Contains(airRule, executed);
        Assert.True(light.IsOn);
        Assert.True(airConditioner.IsOn);
        Assert.Equal(2, CountHandlers(sensor, "TemperatureChanged"));
    }

    [Fact]
    public void Enable_WhenAlreadyEnabled_DoesNotDuplicateSubscriptions()
    {
        var sensor = new MotionSensor("Датчик");
        var light = new LightDevice("Лампа");
        var executed = 0;
        var engine = new AutomationEngine();
        engine.RuleExecuted += (_, _) => executed++;
        var rule = new MotionRule("Освещение", sensor, true, light, AutomationAction.TurnOn);
        engine.AddRule(rule);

        rule.Enable();
        rule.Disable();
        rule.Enable();
        rule.Enable();

        Assert.Equal(1, CountHandlers(sensor, "MotionChanged"));

        sensor.SetMotionDetected(true);

        Assert.Equal(1, executed);
        Assert.True(light.IsOn);
    }

    [Fact]
    public void AddingOrEnablingRule_DoesNotExecuteImmediately()
    {
        var sensor = new TemperatureSensor("Датчик");
        sensor.SetTemperature(30);
        var light = new LightDevice("Лампа");
        var executed = 0;
        var engine = new AutomationEngine();
        engine.RuleExecuted += (_, _) => executed++;
        var rule = CreateTemperatureRule(sensor, light, AutomationAction.TurnOn);

        engine.AddRule(rule);
        rule.Disable();
        rule.Enable();

        Assert.Equal(0, executed);
        Assert.False(light.IsOn);
        Assert.Equal(30, sensor.Temperature);
    }

    [Fact]
    public void RuleExecuted_IsRaisedInUtcWhenDeviceStateChanges()
    {
        var sensor = new MotionSensor("Датчик");
        var light = new LightDevice("Лампа");
        var engine = new AutomationEngine();
        RuleExecutedEventArgs? args = null;
        engine.RuleExecuted += (_, eventArgs) => args = eventArgs;
        var rule = new MotionRule("Освещение", sensor, true, light, AutomationAction.TurnOn);
        engine.AddRule(rule);
        var before = DateTimeOffset.UtcNow;

        sensor.SetMotionDetected(true);
        var after = DateTimeOffset.UtcNow;

        Assert.NotNull(args);
        Assert.Same(rule, args.Rule);
        Assert.Equal(TimeSpan.Zero, args.OccurredAtUtc.Offset);
        Assert.InRange(args.OccurredAtUtc, before.AddSeconds(-1), after.AddSeconds(1));
        Assert.True(light.IsOn);
    }

    [Fact]
    public void RuleExecuted_IsNotRaisedWhenTargetAlreadyHasRequestedState()
    {
        var sensor = new TemperatureSensor("Датчик");
        var light = new LightDevice("Лампа");
        light.TurnOn();
        var executed = 0;
        var engine = new AutomationEngine();
        engine.RuleExecuted += (_, _) => executed++;
        engine.AddRule(CreateTemperatureRule(sensor, light, AutomationAction.TurnOn));

        sensor.SetTemperature(27);

        Assert.Equal(0, executed);
        Assert.True(light.IsOn);
    }

    private static TemperatureRule CreateTemperatureRule(
        TemperatureSensor sensor,
        ISwitchable target,
        AutomationAction action)
    {
        return new TemperatureRule(
            "Правило",
            sensor,
            26,
            TemperatureComparison.GreaterThan,
            target,
            action);
    }

    private static int CountHandlers(object source, string eventName)
    {
        var field = source.GetType().GetField(eventName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        var handler = field.GetValue(source) as Delegate;
        return handler?.GetInvocationList().Length ?? 0;
    }
}
