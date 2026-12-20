using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.Tests;

public class MotionSensorTests
{
    [Fact]
    public void Constructor_SetsMotionNotDetected()
    {
        var sensor = new MotionSensor("Датчик движения");

        Assert.False(sensor.IsMotionDetected);
    }

    [Fact]
    public void SetMotionDetected_True_DetectsMotion()
    {
        var sensor = new MotionSensor("Датчик движения");

        sensor.SetMotionDetected(true);

        Assert.True(sensor.IsMotionDetected);
    }

    [Fact]
    public void SetMotionDetected_False_ClearsDetection()
    {
        var sensor = new MotionSensor("Датчик движения");
        sensor.SetMotionDetected(true);

        sensor.SetMotionDetected(false);

        Assert.False(sensor.IsMotionDetected);
    }

    [Fact]
    public void SetMotionDetected_ChangedValue_RaisesMotionChanged()
    {
        var sensor = new MotionSensor("Датчик движения");
        var raised = 0;
        SensorReadingChangedEventArgs<bool>? args = null;
        sensor.MotionChanged += (_, eventArgs) =>
        {
            raised++;
            args = eventArgs;
        };

        sensor.SetMotionDetected(true);

        Assert.Equal(1, raised);
        Assert.NotNull(args);
        Assert.False(args.PreviousValue);
        Assert.True(args.CurrentValue);
    }

    [Fact]
    public void SetMotionDetected_SameValue_DoesNotRaiseMotionChanged()
    {
        var sensor = new MotionSensor("Датчик движения");
        var raised = 0;
        sensor.MotionChanged += (_, _) => raised++;

        sensor.SetMotionDetected(false);

        Assert.Equal(0, raised);
        Assert.False(sensor.IsMotionDetected);
    }

    [Fact]
    public void SetMotionDetected_Reset_RaisesPreviousAndCurrentValues()
    {
        var sensor = new MotionSensor("Датчик движения");
        sensor.SetMotionDetected(true);
        SensorReadingChangedEventArgs<bool>? args = null;
        sensor.MotionChanged += (_, eventArgs) => args = eventArgs;

        sensor.SetMotionDetected(false);

        Assert.NotNull(args);
        Assert.True(args.PreviousValue);
        Assert.False(args.CurrentValue);
    }
}
