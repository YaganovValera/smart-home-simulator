using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.Tests;

public class TemperatureSensorTests
{
    [Fact]
    public void Constructor_SetsDefaultTemperature()
    {
        var sensor = new TemperatureSensor("Датчик температуры");

        Assert.Equal(22.0, sensor.Temperature);
    }

    [Fact]
    public void SetTemperature_ValidValue_UpdatesTemperature()
    {
        var sensor = new TemperatureSensor("Датчик температуры");

        sensor.SetTemperature(28.5);

        Assert.Equal(28.5, sensor.Temperature);
    }

    [Theory]
    [InlineData(-20)]
    [InlineData(50)]
    public void SetTemperature_BoundaryValues_UpdatesTemperature(double temperature)
    {
        var sensor = new TemperatureSensor("Датчик температуры");

        sensor.SetTemperature(temperature);

        Assert.Equal(temperature, sensor.Temperature);
    }

    [Theory]
    [InlineData(-20.1)]
    [InlineData(50.1)]
    public void SetTemperature_OutOfRange_ThrowsArgumentOutOfRangeException(double temperature)
    {
        var sensor = new TemperatureSensor("Датчик температуры");

        Assert.Throws<ArgumentOutOfRangeException>(() => sensor.SetTemperature(temperature));
        Assert.Equal(22.0, sensor.Temperature);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void SetTemperature_NonFiniteValue_ThrowsArgumentOutOfRangeException(double temperature)
    {
        var sensor = new TemperatureSensor("Датчик температуры");

        Assert.Throws<ArgumentOutOfRangeException>(() => sensor.SetTemperature(temperature));
        Assert.Equal(22.0, sensor.Temperature);
    }

    [Fact]
    public void SetTemperature_ChangedValue_RaisesTemperatureChanged()
    {
        var sensor = new TemperatureSensor("Датчик температуры");
        var raised = 0;
        SensorReadingChangedEventArgs<double>? args = null;
        sensor.TemperatureChanged += (_, eventArgs) =>
        {
            raised++;
            args = eventArgs;
        };

        sensor.SetTemperature(28);

        Assert.Equal(1, raised);
        Assert.NotNull(args);
        Assert.Equal(22.0, args.PreviousValue);
        Assert.Equal(28, args.CurrentValue);
    }

    [Fact]
    public void SetTemperature_SameValue_DoesNotRaiseTemperatureChanged()
    {
        var sensor = new TemperatureSensor("Датчик температуры");
        var raised = 0;
        sensor.TemperatureChanged += (_, _) => raised++;

        sensor.SetTemperature(22.0);

        Assert.Equal(0, raised);
        Assert.Equal(22.0, sensor.Temperature);
    }
}
