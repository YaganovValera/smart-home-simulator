using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SmartHomeSimulator.App.Views;

internal static class DelayedSliderBinding
{
    public static void CommitPendingValues(DependencyObject root)
    {
        if (root is Slider slider)
        {
            Commit(slider);
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            CommitPendingValues(VisualTreeHelper.GetChild(root, i));
        }
    }

    private static void Commit(Slider slider)
    {
        var expression = slider.GetBindingExpression(Slider.ValueProperty);
        if (expression is { ParentBinding.Delay: > 0 })
        {
            expression.UpdateSource();
        }
    }
}
