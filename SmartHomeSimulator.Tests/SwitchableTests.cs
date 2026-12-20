using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.Tests;

public class SwitchableTests
{
    [Fact]
    public void PowerStateChanged_Light_IsRaisedOnlyWhenStateChanges()
    {
        var light = new LightDevice("Лампа");

        AssertPowerChanges(light);
    }

    [Fact]
    public void PowerStateChanged_AirConditioner_IsRaisedOnlyWhenStateChanges()
    {
        var airConditioner = new AirConditionerDevice("Кондиционер");

        AssertPowerChanges(airConditioner);
    }

    private static void AssertPowerChanges(ISwitchable device)
    {
        var observed = new List<bool>();
        device.PowerStateChanged += (_, _) => observed.Add(device.IsOn);

        device.TurnOn();
        device.TurnOn();
        device.TurnOff();
        device.TurnOff();

        Assert.Equal(2, observed.Count);
        Assert.True(observed[0]);
        Assert.False(observed[1]);
        Assert.False(device.IsOn);
    }
}
