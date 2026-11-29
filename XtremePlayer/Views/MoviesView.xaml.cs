using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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

        private void Movie_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is VodInfo movie)
            {
                if (DataContext is MoviesViewModel vm)
                {
                    vm.ShowMovieDetailCommand.Execute(movie);
                }
            }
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
