using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using XtremePlayer.Models;
using XtremePlayer.ViewModels;

namespace XtremePlayer.Views
{
    public partial class LiveTvView : UserControl
    {
        public LiveTvView()
        {
            InitializeComponent();
        }

        public void FocusSearch()
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
        }

        private void ChannelList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is not LiveTvViewModel vm) return;

            // Ignore double-clicks on inline buttons (favorite / play)
            var current = e.OriginalSource as DependencyObject;
            ListBoxItem? itemContainer = null;
            while (current != null)
            {
                if (current is ButtonBase) return;
                if (current is ListBoxItem lbi)
                {
                    itemContainer = lbi;
                    break;
                }
                current = VisualTreeHelper.GetParent(current);
            }

            if (itemContainer?.DataContext is Channel ch)
            {
                vm.PlayChannelCommand.Execute(ch);
                e.Handled = true;
            }
        }

        private void ChannelList_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || DataContext is not LiveTvViewModel vm) return;
            if (vm.SelectedChannel != null)
            {
                vm.PlayChannelCommand.Execute(vm.SelectedChannel);
                e.Handled = true;
            }
        }
    }
}
