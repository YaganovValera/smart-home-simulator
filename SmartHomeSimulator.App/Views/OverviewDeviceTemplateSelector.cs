using System.Windows;
using System.Windows.Controls;
using SmartHomeSimulator.App.ViewModels;

namespace SmartHomeSimulator.App.Views;

public sealed class OverviewDeviceTemplateSelector : DataTemplateSelector
{
    public DataTemplate? LightTemplate { get; set; }

    public DataTemplate? AirConditionerTemplate { get; set; }

    public DataTemplate? TemperatureTemplate { get; set; }

    public DataTemplate? MotionTemplate { get; set; }

    public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
    {
        return item switch
        {
            LightDeviceViewModel => LightTemplate,
            AirConditionerDeviceViewModel => AirConditionerTemplate,
            TemperatureSensorViewModel => TemperatureTemplate,
            MotionSensorViewModel => MotionTemplate,
            _ => base.SelectTemplate(item, container)
        };
    }
}
