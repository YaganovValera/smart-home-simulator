using System.Collections.ObjectModel;
using System.Windows.Input;
using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.App.ViewModels;

public class AutomationViewModel : ViewModelBase, IDisposable
{
    private readonly SmartHome _home;
    private readonly Func<Device, DeviceViewModelBase> _getDeviceViewModel;
    private readonly Dictionary<Guid, RuleExecutionState> _executions = [];
    private Guid? _lastExecutedRuleId;
    private Room? _room;
    private string _ruleName = string.Empty;
    private string _errorMessage = string.Empty;
    private double _threshold = TemperatureSensor.DefaultTemperature;
    private AutomationDeviceOption? _selectedSensor;
    private AutomationConditionOption? _selectedCondition;
    private AutomationDeviceOption? _selectedTarget;
    private AutomationActionOption? _selectedAction;

    public AutomationViewModel(SmartHome home, Func<Device, DeviceViewModelBase> getDeviceViewModel)
    {
        _home = home;
        _getDeviceViewModel = getDeviceViewModel;
        Sensors = [];
        Conditions = [];
        Targets = [];
        Rules = [];
        Actions =
        [
            new AutomationActionOption(AutomationAction.TurnOn, "Включить"),
            new AutomationActionOption(AutomationAction.TurnOff, "Выключить")
        ];
        CreateRuleCommand = new RelayCommand(CreateRule, () => _room is not null);
    }

    public ObservableCollection<AutomationDeviceOption> Sensors { get; }

    public ObservableCollection<AutomationConditionOption> Conditions { get; }

    public ObservableCollection<AutomationDeviceOption> Targets { get; }

    public ObservableCollection<AutomationRuleViewModel> Rules { get; }

    public IReadOnlyList<AutomationActionOption> Actions { get; }

    public ICommand CreateRuleCommand { get; }

    public string RuleName
    {
        get => _ruleName;
        set
        {
            if (_ruleName == value)
            {
                return;
            }

            _ruleName = value;
            OnPropertyChanged();
        }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        set
        {
            if (_errorMessage == value)
            {
                return;
            }

            _errorMessage = value;
            OnPropertyChanged();
        }
    }

    public double Threshold
    {
        get => _threshold;
        set
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return;
            }

            var snapped = Math.Round(value * 2, MidpointRounding.AwayFromZero) / 2.0;
            if (_threshold.Equals(snapped))
            {
                if (!value.Equals(snapped))
                {
                    OnPropertyChanged();
                }

                return;
            }

            _threshold = snapped;
            OnPropertyChanged();
        }
    }

    public bool IsTemperatureThresholdVisible => _selectedSensor?.Device is TemperatureSensor;

    public AutomationDeviceOption? SelectedSensor
    {
        get => _selectedSensor;
        set
        {
            if (ReferenceEquals(_selectedSensor, value))
            {
                return;
            }

            _selectedSensor = value;
            OnPropertyChanged();
            RebuildConditions();
        }
    }

    public AutomationConditionOption? SelectedCondition
    {
        get => _selectedCondition;
        set
        {
            if (ReferenceEquals(_selectedCondition, value))
            {
                return;
            }

            _selectedCondition = value;
            OnPropertyChanged();
        }
    }

    public AutomationDeviceOption? SelectedTarget
    {
        get => _selectedTarget;
        set
        {
            if (ReferenceEquals(_selectedTarget, value))
            {
                return;
            }

            _selectedTarget = value;
            OnPropertyChanged();
        }
    }

    public AutomationActionOption? SelectedAction
    {
        get => _selectedAction;
        set
        {
            if (ReferenceEquals(_selectedAction, value))
            {
                return;
            }

            _selectedAction = value;
            OnPropertyChanged();
        }
    }

    public void UpdateRoom(Room? room)
    {
        _room = room;
        ErrorMessage = string.Empty;
        RefreshDeviceOptions();
        RefreshDisplayedRules();
    }

    public void RefreshDeviceOptions()
    {
        var sensorId = _selectedSensor?.Device.Id;
        var targetId = _selectedTarget?.Device.Id;
        var conditionLabel = _selectedCondition?.Label;

        Sensors.Clear();
        Targets.Clear();

        if (_room is not null)
        {
            foreach (var device in _room.Devices)
            {
                switch (device)
                {
                    case TemperatureSensor or MotionSensor:
                        Sensors.Add(new AutomationDeviceOption(device, DescribeSensor(device)));
                        break;
                    case LightDevice or AirConditionerDevice:
                        Targets.Add(new AutomationDeviceOption(device, DescribeTarget(device)));
                        break;
                }
            }
        }

        SelectedSensor = Sensors.FirstOrDefault(option => option.Device.Id == sensorId);
        SelectedCondition = Conditions.FirstOrDefault(option => option.Label == conditionLabel);
        SelectedTarget = Targets.FirstOrDefault(option => option.Device.Id == targetId);
    }

    public void RefreshDeviceNames()
    {
        RefreshDeviceOptions();
        foreach (var rule in Rules)
        {
            rule.RefreshBindings();
        }
    }

    private void CreateRule()
    {
        try
        {
            var rule = BuildRule();
            _home.AddRule(rule);
            Rules.Add(CreateRuleViewModel(rule));
            RuleName = string.Empty;
            ErrorMessage = string.Empty;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ErrorMessage = exception.Message;
        }
    }

    private AutomationRule BuildRule()
    {
        if (_room is null)
        {
            throw new InvalidOperationException("Выберите комнату.");
        }

        if (string.IsNullOrWhiteSpace(RuleName))
        {
            throw new ArgumentException("Укажите название правила.");
        }

        if (SelectedSensor is null)
        {
            throw new ArgumentException("Выберите датчик.");
        }

        if (SelectedCondition is null)
        {
            throw new ArgumentException("Выберите условие.");
        }

        if (SelectedTarget?.Device is not ISwitchable target)
        {
            throw new ArgumentException("Выберите управляемое устройство.");
        }

        if (SelectedAction is null)
        {
            throw new ArgumentException("Выберите действие.");
        }

        if (!BelongsToRoom(SelectedSensor.Device) || !BelongsToRoom(SelectedTarget.Device))
        {
            throw new InvalidOperationException("Правило можно создать только для устройств выбранной комнаты.");
        }

        return (SelectedSensor.Device, SelectedCondition) switch
        {
            (TemperatureSensor sensor, { Comparison: { } comparison }) =>
                new TemperatureRule(RuleName, sensor, Threshold, comparison, target, SelectedAction.Action),
            (MotionSensor sensor, { ExpectedMotionState: { } expectedMotion }) =>
                new MotionRule(RuleName, sensor, expectedMotion, target, SelectedAction.Action),
            _ => throw new ArgumentException("Выберите датчик и условие.")
        };
    }

    private void DeleteRule(AutomationRule rule)
    {
        _home.RemoveRule(rule.Id);
        var viewModel = Rules.FirstOrDefault(item => item.Id == rule.Id);
        if (viewModel is not null)
        {
            viewModel.Dispose();
            Rules.Remove(viewModel);
        }

        _executions.Remove(rule.Id);
        if (_lastExecutedRuleId == rule.Id)
        {
            _lastExecutedRuleId = null;
        }
    }

    public void RefreshDisplayedRules()
    {
        ClearRuleViewModels();
        if (_room is null)
        {
            return;
        }

        var deviceIds = _room.Devices.Select(device => device.Id).ToHashSet();
        foreach (var rule in _home.Automation.Rules)
        {
            if (deviceIds.Contains(rule.Source.Id))
            {
                Rules.Add(CreateRuleViewModel(rule));
            }
        }
    }

    public void RecordExecution(Guid ruleId, DateTimeOffset executedAt, string deviceName)
    {
        _executions[ruleId] = new RuleExecutionState(executedAt, deviceName);
        _lastExecutedRuleId = ruleId;
        foreach (var rule in Rules)
        {
            if (rule.Id == ruleId)
            {
                rule.ApplyExecution(executedAt, deviceName, true);
            }
            else
            {
                rule.SetLastExecuted(false);
            }
        }
    }

    public void ClearExecutions()
    {
        _executions.Clear();
        _lastExecutedRuleId = null;
        foreach (var rule in Rules)
        {
            rule.ClearExecution();
        }
    }

    public void Dispose()
    {
        ClearRuleViewModels();
        _executions.Clear();
    }

    public void ClearDraft()
    {
        RuleName = string.Empty;
        ErrorMessage = string.Empty;
        SelectedSensor = null;
        SelectedCondition = null;
        SelectedTarget = null;
        SelectedAction = null;
        Threshold = TemperatureSensor.DefaultTemperature;
    }

    private void RebuildConditions()
    {
        Conditions.Clear();

        switch (_selectedSensor?.Device)
        {
            case TemperatureSensor:
                Conditions.Add(new AutomationConditionOption("Выше", TemperatureComparison.GreaterThan, null));
                Conditions.Add(new AutomationConditionOption("Ниже", TemperatureComparison.LessThan, null));
                break;
            case MotionSensor:
                Conditions.Add(new AutomationConditionOption("Движение обнаружено", null, true));
                Conditions.Add(new AutomationConditionOption("Движение отсутствует", null, false));
                break;
        }

        _selectedCondition = null;
        OnPropertyChanged(nameof(SelectedCondition));
        OnPropertyChanged(nameof(IsTemperatureThresholdVisible));
    }

    private bool BelongsToRoom(Device device)
    {
        return _room is not null && _room.Devices.Any(existing => existing.Id == device.Id);
    }

    private AutomationRuleViewModel CreateRuleViewModel(AutomationRule rule)
    {
        var target = rule.Target as Device
            ?? throw new InvalidOperationException("Целевое устройство правила не найдено.");
        var viewModel = new AutomationRuleViewModel(
            rule,
            _getDeviceViewModel(rule.Source),
            _getDeviceViewModel(target),
            DeleteRule);
        if (_executions.TryGetValue(rule.Id, out var execution))
        {
            viewModel.ApplyExecution(
                execution.ExecutedAt,
                execution.DeviceName,
                _lastExecutedRuleId == rule.Id);
        }

        return viewModel;
    }

    private void ClearRuleViewModels()
    {
        foreach (var rule in Rules)
        {
            rule.Dispose();
        }

        Rules.Clear();
    }

    private sealed record RuleExecutionState(DateTimeOffset ExecutedAt, string DeviceName);

    private static string DescribeSensor(Device device)
    {
        return device switch
        {
            TemperatureSensor => $"Температура «{device.Name}»",
            MotionSensor => $"Движение «{device.Name}»",
            _ => device.Name
        };
    }

    private static string DescribeTarget(Device device)
    {
        return device switch
        {
            LightDevice => $"Лампа «{device.Name}»",
            AirConditionerDevice => $"Кондиционер «{device.Name}»",
            _ => device.Name
        };
    }
}

public sealed class AutomationDeviceOption
{
    public AutomationDeviceOption(Device device, string label)
    {
        Device = device;
        Label = label;
    }

    public Device Device { get; }

    public string Label { get; }
}

public sealed class AutomationConditionOption
{
    public AutomationConditionOption(
        string label,
        TemperatureComparison? comparison,
        bool? expectedMotionState)
    {
        Label = label;
        Comparison = comparison;
        ExpectedMotionState = expectedMotionState;
    }

    public string Label { get; }

    public TemperatureComparison? Comparison { get; }

    public bool? ExpectedMotionState { get; }
}

public sealed class AutomationActionOption
{
    public AutomationActionOption(AutomationAction action, string label)
    {
        Action = action;
        Label = label;
    }

    public AutomationAction Action { get; }

    public string Label { get; }
}
