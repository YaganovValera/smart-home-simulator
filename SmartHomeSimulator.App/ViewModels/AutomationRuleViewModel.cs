using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.App.ViewModels;

public class AutomationRuleViewModel : ViewModelBase, IDisposable
{
    private readonly AutomationRule _rule;
    private readonly DeviceViewModelBase _source;
    private readonly DeviceViewModelBase _target;
    private DateTimeOffset? _lastExecutedAt;
    private string _lastChangedDeviceName = string.Empty;
    private bool _isLastExecuted;

    public AutomationRuleViewModel(
        AutomationRule rule,
        DeviceViewModelBase source,
        DeviceViewModelBase target,
        Action<AutomationRule> delete)
    {
        _rule = rule;
        _source = source;
        _target = target;
        _source.PropertyChanged += OnDevicePropertyChanged;
        _target.PropertyChanged += OnDevicePropertyChanged;
        DeleteCommand = new RelayCommand(() => delete(rule));
    }

    public Guid Id => _rule.Id;

    public string Name => _rule.Name;

    public string SourceName => _source.Name;

    public bool IsTemperatureSource => _source is TemperatureSensorViewModel;

    public string SourceReading => _source switch
    {
        TemperatureSensorViewModel temperature =>
            $"{temperature.Temperature.ToString("0.#", CultureInfo.CurrentCulture)} °C",
        MotionSensorViewModel motion => motion.IsMotionDetected ? "Движение обнаружено" : "Нет движения",
        _ => "—"
    };

    public string ConditionText => _rule switch
    {
        TemperatureRule temperature => temperature.Comparison == TemperatureComparison.GreaterThan
            ? $"> {FormatThreshold(temperature.Threshold)} °C"
            : $"< {FormatThreshold(temperature.Threshold)} °C",
        MotionRule motion => motion.ExpectedMotionState ? "Движение обнаружено" : "Движение отсутствует",
        _ => "Условие"
    };

    public bool IsConditionMet => _rule switch
    {
        TemperatureRule temperature when _source is TemperatureSensorViewModel sensor =>
            temperature.Comparison == TemperatureComparison.GreaterThan
                ? sensor.Temperature > temperature.Threshold
                : sensor.Temperature < temperature.Threshold,
        MotionRule motion when _source is MotionSensorViewModel sensor =>
            sensor.IsMotionDetected == motion.ExpectedMotionState,
        _ => false
    };

    public string ConditionMatchText => IsConditionMet ? "Условие выполняется" : "Условие не выполняется";

    public string TargetName => _target.Name;

    public bool IsLightTarget => _target is LightDeviceViewModel;

    public string ActionText => _rule.Action == AutomationAction.TurnOn ? "Включить" : "Выключить";

    public bool IsTargetOn => _target switch
    {
        LightDeviceViewModel light => light.IsOn,
        AirConditionerDeviceViewModel air => air.IsOn,
        _ => false
    };

    public string TargetPowerText => IsTargetOn ? "Включено" : "Выключено";

    public bool HasExecution => _lastExecutedAt is not null;

    public bool IsLastExecuted
    {
        get => _isLastExecuted;
        private set
        {
            if (_isLastExecuted == value)
            {
                return;
            }

            _isLastExecuted = value;
            OnPropertyChanged();
        }
    }

    public string LastExecutionText => _lastExecutedAt is { } executedAt
        ? $"Сработало в {executedAt.ToLocalTime().ToString("HH:mm:ss", CultureInfo.CurrentCulture)}; изменено: {_lastChangedDeviceName}"
        : string.Empty;

    public bool IsEnabled
    {
        get => _rule.IsEnabled;
        set
        {
            if (_rule.IsEnabled == value)
            {
                return;
            }

            if (value)
            {
                _rule.Enable();
            }
            else
            {
                _rule.Disable();
            }

            OnPropertyChanged();
        }
    }

    public ICommand DeleteCommand { get; }

    public void RefreshBindings()
    {
        OnDevicePropertyChanged(this, new PropertyChangedEventArgs(string.Empty));
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(ConditionText));
        OnPropertyChanged(nameof(ActionText));
    }

    public void ApplyExecution(DateTimeOffset executedAt, string deviceName, bool isLastExecuted)
    {
        _lastExecutedAt = executedAt;
        _lastChangedDeviceName = deviceName;
        IsLastExecuted = isLastExecuted;
        OnPropertyChanged(nameof(HasExecution));
        OnPropertyChanged(nameof(LastExecutionText));
    }

    public void ClearExecution()
    {
        _lastExecutedAt = null;
        _lastChangedDeviceName = string.Empty;
        IsLastExecuted = false;
        OnPropertyChanged(nameof(HasExecution));
        OnPropertyChanged(nameof(LastExecutionText));
    }

    public void SetLastExecuted(bool isLastExecuted)
    {
        IsLastExecuted = isLastExecuted;
    }

    public void Dispose()
    {
        _source.PropertyChanged -= OnDevicePropertyChanged;
        _target.PropertyChanged -= OnDevicePropertyChanged;
    }

    private void OnDevicePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged(nameof(SourceName));
        OnPropertyChanged(nameof(SourceReading));
        OnPropertyChanged(nameof(IsConditionMet));
        OnPropertyChanged(nameof(ConditionMatchText));
        OnPropertyChanged(nameof(TargetName));
        OnPropertyChanged(nameof(IsTargetOn));
        OnPropertyChanged(nameof(TargetPowerText));
    }

    private static string FormatThreshold(double threshold)
    {
        return threshold.ToString("0.#", CultureInfo.CurrentCulture);
    }
}
