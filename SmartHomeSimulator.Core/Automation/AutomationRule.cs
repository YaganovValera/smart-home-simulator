namespace SmartHomeSimulator.Core.Automation;

public abstract class AutomationRule
{
    private bool _handlersAttached;

    protected AutomationRule(string name, Device source, ISwitchable target, AutomationAction action)
        : this(Guid.NewGuid(), name, source, target, action)
    {
    }

    internal AutomationRule(Guid id, string name, Device source, ISwitchable target, AutomationAction action)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название не может быть пустым.", nameof(name));
        }

        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(nameof(action), action, "Неизвестное действие автоматизации.");
        }

        Id = id;
        Name = name.Trim();
        Source = source;
        Target = target;
        Action = action;
        IsEnabled = true;
    }

    public Guid Id { get; }

    public string Name { get; }

    public bool IsEnabled { get; private set; }

    public Device Source { get; }

    public ISwitchable Target { get; }

    public AutomationAction Action { get; }

    internal event EventHandler? ActionExecuted;

    public void Enable()
    {
        IsEnabled = true;
    }

    public void Disable()
    {
        IsEnabled = false;
    }

    internal void Connect()
    {
        if (_handlersAttached)
        {
            return;
        }

        AttachHandlers();
        _handlersAttached = true;
    }

    internal void Disconnect()
    {
        if (!_handlersAttached)
        {
            return;
        }

        DetachHandlers();
        _handlersAttached = false;
    }

    protected abstract void AttachHandlers();

    protected abstract void DetachHandlers();

    protected void ExecuteAction()
    {
        if (!IsEnabled)
        {
            return;
        }

        var shouldBeOn = Action == AutomationAction.TurnOn;
        if (Target.IsOn == shouldBeOn)
        {
            return;
        }

        var wasOn = Target.IsOn;
        if (shouldBeOn)
        {
            Target.TurnOn();
        }
        else
        {
            Target.TurnOff();
        }

        if (Target.IsOn != wasOn)
        {
            ActionExecuted?.Invoke(this, EventArgs.Empty);
        }
    }
}
