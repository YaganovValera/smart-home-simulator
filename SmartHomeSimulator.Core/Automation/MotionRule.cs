namespace SmartHomeSimulator.Core.Automation;

public class MotionRule : AutomationRule
{
    private readonly MotionSensor _sensor;

    public MotionRule(
        string name,
        MotionSensor source,
        bool expectedMotionState,
        ISwitchable target,
        AutomationAction action)
        : this(Guid.NewGuid(), name, source, expectedMotionState, target, action)
    {
    }

    internal MotionRule(
        Guid id,
        string name,
        MotionSensor source,
        bool expectedMotionState,
        ISwitchable target,
        AutomationAction action)
        : base(id, name, source, target, action)
    {
        _sensor = source;
        ExpectedMotionState = expectedMotionState;
    }

    public bool ExpectedMotionState { get; }

    protected override void AttachHandlers()
    {
        _sensor.MotionChanged += OnMotionChanged;
    }

    protected override void DetachHandlers()
    {
        _sensor.MotionChanged -= OnMotionChanged;
    }

    private void OnMotionChanged(object? sender, SensorReadingChangedEventArgs<bool> args)
    {
        if (args.CurrentValue != ExpectedMotionState)
        {
            return;
        }

        ExecuteAction();
    }
}
