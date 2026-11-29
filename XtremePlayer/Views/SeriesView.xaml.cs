using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using XtremePlayer.Models;
using XtremePlayer.ViewModels;

namespace XtremePlayer.Views
{
    public partial class SeriesView : UserControl
    {
        public SeriesView()
        {
            InitializeComponent();
        }

        public void FocusSearch()
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
        }

        private void Series_Click(object sender, MouseButtonEventArgs e)
        {
            var dep = e.OriginalSource as DependencyObject;
            while (dep != null && !ReferenceEquals(dep, sender))
            {
                if (dep is ButtonBase) return;
                dep = VisualTreeHelper.GetParent(dep);
            }

            if (sender is FrameworkElement fe && fe.DataContext is SeriesInfo series && DataContext is SeriesViewModel vm)
                vm.ShowSeriesDetailCommand.Execute(series);
        }

        private void Backdrop_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (ReferenceEquals(e.OriginalSource, sender) && DataContext is SeriesViewModel vm)
            {
                vm.CloseDetailCommand.Execute(null);
            }
        }
    }
}
