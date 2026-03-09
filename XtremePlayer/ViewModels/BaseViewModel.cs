using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace XtremePlayer.ViewModels
{
    public partial class BaseViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private string _loadingMessage = "Loading...";

        [ObservableProperty]
        private string? _errorMessage;

        [ObservableProperty]
        private bool _hasError;

        partial void OnErrorMessageChanged(string? value)
        {
            HasError = !string.IsNullOrEmpty(value);
        }

        protected void SetLoading(bool loading, string message = "Loading...")
        {
            IsLoading = loading;
            LoadingMessage = message;
            if (loading) ErrorMessage = null;
        }

        protected void SetError(string message)
        {
            IsLoading = false;
            ErrorMessage = message;
        }

        [RelayCommand]
        private void ClearError()
        {
            ErrorMessage = null;
        }
    }
}
