using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
