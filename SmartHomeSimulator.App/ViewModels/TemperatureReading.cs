namespace SmartHomeSimulator.App.ViewModels;

public sealed record TemperatureReading(DateTimeOffset MeasuredAt, double Temperature);
