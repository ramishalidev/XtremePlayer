using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace XtremePlayer.Views
{
    public partial class DashboardView : UserControl
    {
        public event Action<string>? NavigateRequested;

        public DashboardView()
        {
            InitializeComponent();
        }

        private void LiveTV_Click(object sender, MouseButtonEventArgs e) => NavigateRequested?.Invoke("LiveTV");
        private void Movies_Click(object sender, MouseButtonEventArgs e) => NavigateRequested?.Invoke("Movies");
        private void Series_Click(object sender, MouseButtonEventArgs e) => NavigateRequested?.Invoke("Series");
        private void CatchUp_Click(object sender, MouseButtonEventArgs e) => NavigateRequested?.Invoke("LiveTV");
        private void Favorites_Click(object sender, MouseButtonEventArgs e) => NavigateRequested?.Invoke("Favorites");
        private void Settings_Click(object sender, MouseButtonEventArgs e) => NavigateRequested?.Invoke("Settings");
    }
}
