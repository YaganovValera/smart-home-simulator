namespace SmartHomeSimulator.Core.Automation;

public class AutomationEngine
{
    private readonly List<AutomationRule> _rules = [];

    public IReadOnlyList<AutomationRule> Rules => _rules.AsReadOnly();

    public event EventHandler<RuleExecutedEventArgs>? RuleExecuted;

    internal void AddRule(AutomationRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);

        if (_rules.Any(existing => existing.Id == rule.Id))
        {
            throw new InvalidOperationException("Правило с таким идентификатором уже зарегистрировано.");
        }

        if (_rules.Any(existing => HasSameCondition(existing, rule)))
        {
            throw new InvalidOperationException(
                "Правило с тем же источником, условием и целевым устройством уже существует.");
        }

        rule.ActionExecuted += OnRuleActionExecuted;
        _rules.Add(rule);
        rule.Connect();
    }

    internal void RemoveRule(Guid ruleId)
    {
        var rule = _rules.FirstOrDefault(existing => existing.Id == ruleId);
        if (rule is null)
        {
            throw new InvalidOperationException("Правило не найдено.");
        }

        rule.Disconnect();
        rule.ActionExecuted -= OnRuleActionExecuted;
        _rules.Remove(rule);
    }

    internal void RemoveRulesForDevice(Guid deviceId)
    {
        var rules = _rules.Where(rule => rule.Source.Id == deviceId || (rule.Target as Device)?.Id == deviceId)
            .ToArray();
        foreach (var rule in rules)
        {
            RemoveRule(rule.Id);
        }
    }

    private void OnRuleActionExecuted(object? sender, EventArgs e)
    {
        if (sender is not AutomationRule rule)
        {
            return;
        }

        RuleExecuted?.Invoke(this, new RuleExecutedEventArgs(rule, DateTimeOffset.UtcNow));
    }

    private static bool HasSameCondition(AutomationRule existing, AutomationRule candidate)
    {
        if (existing.Source.Id != candidate.Source.Id || !SameTarget(existing.Target, candidate.Target))
        {
            return false;
        }

        return (existing, candidate) switch
        {
            (TemperatureRule left, TemperatureRule right) =>
                left.Comparison == right.Comparison && left.Threshold == right.Threshold,
            (MotionRule left, MotionRule right) =>
                left.ExpectedMotionState == right.ExpectedMotionState,
            _ => false
        };
    }

    private static bool SameTarget(ISwitchable left, ISwitchable right)
    {
        if (left is Device leftDevice && right is Device rightDevice)
        {
            return leftDevice.Id == rightDevice.Id;
        }

        return ReferenceEquals(left, right);
    }
}
