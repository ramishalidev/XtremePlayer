using System.Threading;
using System.Windows;
using XtremePlayer.Services;

namespace XtremePlayer
{
    public partial class App : Application
    {
        private Mutex? _instanceMutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Signal Inno Setup when the application is running so upgrades can close it cleanly
            _instanceMutex = new Mutex(false, "XtremePlayerSingleInstanceMutex");

            DispatcherUnhandledException += (_, args) =>
            {
                SettingsService.LogError("DispatcherUnhandledException", args.Exception);
                MessageBox.Show(
                    $"An unexpected error occurred:\n\n{args.Exception.Message}",
                    "Xtreme IPTV Player - Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                args.Handled = true;
            };

            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            {
                if (args.ExceptionObject is Exception ex)
                    SettingsService.LogError("AppDomain.UnhandledException", ex);
            };

            TaskScheduler.UnobservedTaskException += (_, args) =>
            {
                SettingsService.LogError("TaskScheduler.UnobservedTaskException", args.Exception);
                args.SetObserved();
            };
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _instanceMutex?.Dispose();
            _instanceMutex = null;
            base.OnExit(e);
        }
    }
}
