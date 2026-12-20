namespace SmartHomeSimulator.Core.Automation;

public sealed class RuleExecutedEventArgs : EventArgs
{
    public RuleExecutedEventArgs(AutomationRule rule, DateTimeOffset occurredAtUtc)
    {
        ArgumentNullException.ThrowIfNull(rule);
        Rule = rule;
        OccurredAtUtc = occurredAtUtc.ToUniversalTime();
    }

    public AutomationRule Rule { get; }

    public DateTimeOffset OccurredAtUtc { get; }
}
