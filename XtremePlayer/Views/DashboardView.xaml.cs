using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using XtremePlayer.Models;
using XtremePlayer.ViewModels;

namespace XtremePlayer.Views
{
    public partial class DashboardView : UserControl
    {
        public DashboardView()
        {
            InitializeComponent();
        }

        private void HistoryCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is DashboardViewModel vm && sender is FrameworkElement el && el.DataContext is WatchHistoryItem item)
                vm.PlayHistoryItemCommand.Execute(item);
        }

        private void FavoriteChannel_Click(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is DashboardViewModel vm && sender is FrameworkElement el && el.DataContext is FavoriteItem fav)
                vm.PlayFavoriteChannelCommand.Execute(fav);
        }
    }
}
