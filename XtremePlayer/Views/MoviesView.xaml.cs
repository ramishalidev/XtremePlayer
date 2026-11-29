using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using XtremePlayer.Models;
using XtremePlayer.ViewModels;

namespace XtremePlayer.Views
{
    public partial class MoviesView : UserControl
    {
        public MoviesView()
        {
            InitializeComponent();
        }

        public void FocusSearch()
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
        }

        private void Movie_Click(object sender, MouseButtonEventArgs e)
        {
            var dep = e.OriginalSource as DependencyObject;
            while (dep != null && !ReferenceEquals(dep, sender))
            {
                if (dep is ButtonBase) return;
                dep = VisualTreeHelper.GetParent(dep);
            }

            if (sender is FrameworkElement fe && fe.DataContext is VodInfo movie && DataContext is MoviesViewModel vm)
                vm.ShowMovieDetailCommand.Execute(movie);
        }

        private void Backdrop_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (ReferenceEquals(e.OriginalSource, sender) && DataContext is MoviesViewModel vm)
            {
                vm.CloseDetailCommand.Execute(null);
            }
        }
    }
}
