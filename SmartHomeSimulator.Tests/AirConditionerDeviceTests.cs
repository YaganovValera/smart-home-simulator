using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.Tests;

public class AirConditionerDeviceTests
{
    [Fact]
    public void Constructor_SetsDefaultOffStateAndTargetTemperature()
    {
        var airConditioner = new AirConditionerDevice("Кондиционер");

        Assert.False(airConditioner.IsOn);
        Assert.Equal(23, airConditioner.TargetTemperature);
    }

    [Fact]
    public void TurnOnAndTurnOff_UpdateIsOn()
    {
        var airConditioner = new AirConditionerDevice("Кондиционер");

        airConditioner.TurnOn();
        Assert.True(airConditioner.IsOn);

        airConditioner.TurnOff();
        Assert.False(airConditioner.IsOn);
    }

    [Fact]
    public void SetTargetTemperature_ValidValue_UpdatesTemperatureWithoutTurningOn()
    {
        var airConditioner = new AirConditionerDevice("Кондиционер");
        var raised = 0;
        airConditioner.PowerStateChanged += (_, _) => raised++;

        airConditioner.SetTargetTemperature(21);

        Assert.Equal(21, airConditioner.TargetTemperature);
        Assert.False(airConditioner.IsOn);
        Assert.Equal(0, raised);
    }

    [Theory]
    [InlineData(16)]
    [InlineData(30)]
    public void SetTargetTemperature_BoundaryValues_UpdatesTemperature(int temperature)
    {
        var airConditioner = new AirConditionerDevice("Кондиционер");

        airConditioner.SetTargetTemperature(temperature);

        Assert.Equal(temperature, airConditioner.TargetTemperature);
        Assert.False(airConditioner.IsOn);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(31)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void SetTargetTemperature_InvalidValue_ThrowsArgumentOutOfRangeException(int temperature)
    {
        var airConditioner = new AirConditionerDevice("Кондиционер");

        Assert.Throws<ArgumentOutOfRangeException>(() => airConditioner.SetTargetTemperature(temperature));
        Assert.Equal(23, airConditioner.TargetTemperature);
        Assert.False(airConditioner.IsOn);
    }

    [Fact]
    public void SetTargetTemperature_InvalidValue_PreservesChangedState()
    {
        var airConditioner = new AirConditionerDevice("Кондиционер");
        airConditioner.TurnOn();
        airConditioner.SetTargetTemperature(20);
        var raised = 0;
        airConditioner.PowerStateChanged += (_, _) => raised++;

        Assert.Throws<ArgumentOutOfRangeException>(() => airConditioner.SetTargetTemperature(15));

        Assert.True(airConditioner.IsOn);
        Assert.Equal(20, airConditioner.TargetTemperature);
        Assert.Equal(0, raised);
    }
}
