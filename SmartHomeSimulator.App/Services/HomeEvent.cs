using System.Globalization;

namespace SmartHomeSimulator.App.Services;

public sealed class HomeEvent
{
    public HomeEvent(
        DateTimeOffset occurredAtUtc,
        HomeEventKind kind,
        string message,
        Guid? roomId = null,
        Guid? deviceId = null,
        Guid? ruleId = null,
        Guid? sourceDeviceId = null,
        Guid? targetDeviceId = null)
    {
        OccurredAtUtc = occurredAtUtc.ToUniversalTime();
        Kind = kind;
        Message = message;
        RoomId = roomId;
        DeviceId = deviceId;
        RuleId = ruleId;
        SourceDeviceId = sourceDeviceId;
        TargetDeviceId = targetDeviceId;
        DisplayText =
            $"{OccurredAtUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.CurrentCulture)} | {message}";
    }

    public DateTimeOffset OccurredAtUtc { get; }

    public HomeEventKind Kind { get; }

    public Guid? RoomId { get; }

    public Guid? DeviceId { get; }

    public Guid? RuleId { get; }

    public Guid? SourceDeviceId { get; }

    public Guid? TargetDeviceId { get; }

    public string Message { get; }

    public string DisplayText { get; }

    public override string ToString() => DisplayText;
}
