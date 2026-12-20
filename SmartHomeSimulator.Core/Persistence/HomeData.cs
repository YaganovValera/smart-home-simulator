using System.Text.Json.Serialization;
using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.Core.Persistence;

internal sealed record HomeData(int SchemaVersion, Guid Id, string Name, RoomData[] Rooms, RuleData[] Rules);

internal sealed record RoomData(Guid Id, string Name, DeviceData[] Devices);

[JsonPolymorphic(TypeDiscriminatorPropertyName = "Type")]
[JsonDerivedType(typeof(LightData), "LightDevice")]
[JsonDerivedType(typeof(AirConditionerData), "AirConditionerDevice")]
[JsonDerivedType(typeof(TemperatureSensorData), "TemperatureSensor")]
[JsonDerivedType(typeof(MotionSensorData), "MotionSensor")]
internal abstract record DeviceData(Guid Id, string Name);

internal sealed record LightData(Guid Id, string Name, bool IsOn, int Brightness) : DeviceData(Id, Name);

internal sealed record AirConditionerData(Guid Id, string Name, bool IsOn, int TargetTemperature)
    : DeviceData(Id, Name);

internal sealed record TemperatureSensorData(Guid Id, string Name, double Temperature) : DeviceData(Id, Name);

internal sealed record MotionSensorData(Guid Id, string Name, bool IsMotionDetected) : DeviceData(Id, Name);

[JsonPolymorphic(TypeDiscriminatorPropertyName = "Type")]
[JsonDerivedType(typeof(TemperatureRuleData), "TemperatureRule")]
[JsonDerivedType(typeof(MotionRuleData), "MotionRule")]
internal abstract record RuleData(
    Guid Id, string Name, bool IsEnabled, AutomationAction Action, Guid SourceId, Guid TargetId);

internal sealed record TemperatureRuleData(
    Guid Id, string Name, bool IsEnabled, AutomationAction Action, Guid SourceId, Guid TargetId,
    double Threshold, TemperatureComparison Comparison)
    : RuleData(Id, Name, IsEnabled, Action, SourceId, TargetId);

internal sealed record MotionRuleData(
    Guid Id, string Name, bool IsEnabled, AutomationAction Action, Guid SourceId, Guid TargetId,
    bool ExpectedMotionState)
    : RuleData(Id, Name, IsEnabled, Action, SourceId, TargetId);
