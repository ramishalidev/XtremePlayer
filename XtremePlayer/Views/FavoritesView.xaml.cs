using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using XtremePlayer.Models;
using XtremePlayer.ViewModels;

namespace XtremePlayer.Views
{
    public partial class FavoritesView : UserControl
    {
        public FavoritesView()
        {
            InitializeComponent();
        }

        public void FocusSearch()
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
        }

        private void FavoriteCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is FavoritesViewModel vm && sender is FrameworkElement el && el.DataContext is FavoriteItem item)
                vm.OpenItemCommand.Execute(item);
        }

        private void StopCardBubble_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
        }
    }
}
