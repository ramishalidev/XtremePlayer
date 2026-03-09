using CommunityToolkit.Mvvm.ComponentModel;
using XtremePlayer.Models;

namespace XtremePlayer.ViewModels
{
    public partial class DashboardViewModel : BaseViewModel
    {
        [ObservableProperty]
        private string _accountName = string.Empty;

        [ObservableProperty]
        private string _accountStatus = string.Empty;

        [ObservableProperty]
        private string _expiryDate = string.Empty;

        [ObservableProperty]
        private string _activeConnections = "0";

        [ObservableProperty]
        private string _maxConnections = "0";

        [ObservableProperty]
        private string _isTrial = "No";

        public DashboardViewModel(UserAccount account)
        {
            AccountName = account.Name;

            if (account.UserInfo != null)
            {
                AccountStatus = account.UserInfo.Status;
                ActiveConnections = account.UserInfo.ActiveCons;
                MaxConnections = account.UserInfo.MaxConnections;
                IsTrial = account.UserInfo.IsTrial == "1" ? "Yes" : "No";

                if (account.UserInfo.ExpDate != null && long.TryParse(account.UserInfo.ExpDate, out var expTimestamp))
                {
                    var expDate = DateTimeOffset.FromUnixTimeSeconds(expTimestamp).LocalDateTime;
                    ExpiryDate = expDate.ToString("MMM dd, yyyy");
                }
                else
                {
                    ExpiryDate = "Unlimited";
                }
            }
        }
    }
}
