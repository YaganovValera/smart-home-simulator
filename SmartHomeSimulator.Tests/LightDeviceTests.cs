using SmartHomeSimulator.Core;

namespace SmartHomeSimulator.Tests;

public class LightDeviceTests
{
    [Fact]
    public void Constructor_SetsDefaultOffStateAndFullBrightness()
    {
        var light = new LightDevice("Лампа");

        Assert.False(light.IsOn);
        Assert.Equal(100, light.Brightness);
    }

    [Fact]
    public void TurnOn_SetsIsOnToTrue()
    {
        var light = new LightDevice("Лампа");

        light.TurnOn();

        Assert.True(light.IsOn);
    }

    [Fact]
    public void TurnOff_SetsIsOnToFalse()
    {
        var light = new LightDevice("Лампа");
        light.TurnOn();

        light.TurnOff();

        Assert.False(light.IsOn);
    }

    [Fact]
    public void SetBrightness_ValidValue_UpdatesBrightness()
    {
        var light = new LightDevice("Лампа");

        light.SetBrightness(40);

        Assert.Equal(40, light.Brightness);
    }

    [Fact]
    public void SetBrightness_Zero_UpdatesBrightness()
    {
        var light = new LightDevice("Лампа");

        light.SetBrightness(0);

        Assert.Equal(0, light.Brightness);
    }

    [Fact]
    public void SetBrightness_OneHundred_UpdatesBrightness()
    {
        var light = new LightDevice("Лампа");
        light.SetBrightness(40);

        light.SetBrightness(100);

        Assert.Equal(100, light.Brightness);
    }

    [Fact]
    public void SetBrightness_DoesNotTurnLightOn()
    {
        var light = new LightDevice("Лампа");

        light.SetBrightness(25);

        Assert.False(light.IsOn);
        Assert.Equal(25, light.Brightness);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void SetBrightness_InvalidValue_ThrowsArgumentOutOfRangeException(int brightness)
    {
        var light = new LightDevice("Лампа");

        Assert.Throws<ArgumentOutOfRangeException>(() => light.SetBrightness(brightness));
        Assert.Equal(100, light.Brightness);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_EmptyName_ThrowsArgumentException(string? name)
    {
        Assert.Throws<ArgumentException>(() => new LightDevice(name!));
    }
}
