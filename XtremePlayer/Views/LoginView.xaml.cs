using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using XtremePlayer.Models;
using XtremePlayer.ViewModels;

namespace XtremePlayer.Views
{
    public partial class LoginView : UserControl
    {
        public LoginView()
        {
            InitializeComponent();
        }

        public void ClearPassword()
        {
            PasswordBox.Clear();
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is LoginViewModel vm)
            {
                vm.SetPassword(PasswordBox.Password);
            }
        }

        private void BrowseM3u_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select M3U / M3U8 Playlist",
                Filter = "Playlist Files (*.m3u;*.m3u8)|*.m3u;*.m3u8|All Files (*.*)|*.*"
            };

            if (dialog.ShowDialog() == true && DataContext is LoginViewModel vm)
            {
                vm.M3uSource = dialog.FileName;
            }
        }

        private void SavedAccount_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is UserAccount account)
            {
                if (DataContext is LoginViewModel vm)
                {
                    vm.SelectedAccount = account;
                    vm.LoginWithSavedAccountCommand.Execute(null);
                }
            }
        }
    }
}
