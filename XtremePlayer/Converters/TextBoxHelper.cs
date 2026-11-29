using System.Windows;
using System.Windows.Controls;

namespace XtremePlayer.Converters
{
    /// <summary>
    /// Attached helper enabling a one-click clear button inside styled TextBox templates.
    /// </summary>
    public static class TextBoxHelper
    {
        public static readonly DependencyProperty ClearButtonProperty =
            DependencyProperty.RegisterAttached(
                "ClearButton",
                typeof(bool),
                typeof(TextBoxHelper),
                new PropertyMetadata(false, OnClearButtonChanged));

        public static bool GetClearButton(DependencyObject obj) => (bool)obj.GetValue(ClearButtonProperty);
        public static void SetClearButton(DependencyObject obj, bool value) => obj.SetValue(ClearButtonProperty, value);

        private static void OnClearButtonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Button button) return;

            if ((bool)e.NewValue)
                button.Click += ClearButton_Click;
            else
                button.Click -= ClearButton_Click;
        }

        private static void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { TemplatedParent: TextBox textBox })
            {
                textBox.Clear();
                textBox.Focus();
            }
        }
    }
}
