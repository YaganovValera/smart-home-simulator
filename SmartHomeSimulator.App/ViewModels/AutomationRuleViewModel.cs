using System.Globalization;
using System.Windows.Input;
using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Automation;

namespace SmartHomeSimulator.App.ViewModels;

public class AutomationRuleViewModel : ViewModelBase
{
    private readonly AutomationRule _rule;

    public AutomationRuleViewModel(AutomationRule rule, Action<AutomationRule> delete)
    {
        _rule = rule;
        DeleteCommand = new RelayCommand(() => delete(rule));
    }

    public Guid Id => _rule.Id;

    public string Name => _rule.Name;

    public string Summary => BuildSummary(_rule);

    internal void RefreshSummary()
    {
        OnPropertyChanged(nameof(Summary));
    }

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

    private static string BuildSummary(AutomationRule rule)
    {
        var condition = rule switch
        {
            TemperatureRule temperature => temperature.Comparison == TemperatureComparison.GreaterThan
                ? $"выше {FormatThreshold(temperature.Threshold)} °C"
                : $"ниже {FormatThreshold(temperature.Threshold)} °C",
            MotionRule motion => motion.ExpectedMotionState
                ? "движение обнаружено"
                : "движение отсутствует",
            _ => "условие"
        };

        var target = rule.Target as Device;
        var targetLabel = target switch
        {
            LightDevice => $"лампа «{target.Name}»",
            AirConditionerDevice => $"кондиционер «{target.Name}»",
            _ => $"устройство «{target?.Name ?? "устройство"}»"
        };
        var action = rule.Action == AutomationAction.TurnOn ? "включить" : "выключить";
        return $"{rule.Source.Name}: {condition} → {targetLabel}: {action}";
    }

    private static string FormatThreshold(double threshold)
    {
        return threshold.ToString("0.#", CultureInfo.CurrentCulture);
    }
}
