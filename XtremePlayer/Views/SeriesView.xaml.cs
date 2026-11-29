using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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

        private void Series_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is SeriesInfo series)
            {
                if (DataContext is SeriesViewModel vm)
                {
                    vm.ShowSeriesDetailCommand.Execute(series);
                }
            }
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
