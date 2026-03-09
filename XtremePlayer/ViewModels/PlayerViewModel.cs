using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibVLCSharp.Shared;

namespace XtremePlayer.ViewModels
{
    public partial class PlayerViewModel : BaseViewModel, IDisposable
    {
        private LibVLC? _libVlc;
        private MediaPlayer? _mediaPlayer;
        private readonly DispatcherTimer _positionTimer;
        private bool _disposed;

        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private string _streamUrl = string.Empty;

        [ObservableProperty]
        private bool _isPlaying;

        [ObservableProperty]
        private bool _isPaused;

        [ObservableProperty]
        private double _volume = 80;

        [ObservableProperty]
        private bool _isMuted;

        [ObservableProperty]
        private double _position; // 0-100

        [ObservableProperty]
        private TimeSpan _currentTime;

        [ObservableProperty]
        private TimeSpan _totalTime;

        [ObservableProperty]
        private bool _isFullScreen;

        [ObservableProperty]
        private bool _showControls = true;

        [ObservableProperty]
        private string _aspectRatio = string.Empty;

        [ObservableProperty]
        private bool _isLiveStream;

        public MediaPlayer? MediaPlayer => _mediaPlayer;
        public LibVLC? LibVLC => _libVlc;

        public event Action? FullScreenToggled;
        public event Action? CloseRequested;

        public PlayerViewModel()
        {
            _positionTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };
            _positionTimer.Tick += PositionTimer_Tick;
        }

        public void Initialize(bool hardwareAcceleration = true)
        {
            Core.Initialize();

            var options = new List<string>
            {
                "--no-osd",
                "--network-caching=3000",
                "--live-caching=3000"
            };

            if (hardwareAcceleration)
            {
                options.Add("--avcodec-hw=any");
            }

            _libVlc = new LibVLC(options.ToArray());
            _mediaPlayer = new MediaPlayer(_libVlc);

            _mediaPlayer.Playing += (_, _) =>
            {
                System.Windows.Application.Current?.Dispatcher.Invoke(() =>
                {
                    IsPlaying = true;
                    IsPaused = false;
                    _positionTimer.Start();
                });
            };

            _mediaPlayer.Paused += (_, _) =>
            {
                System.Windows.Application.Current?.Dispatcher.Invoke(() =>
                {
                    IsPaused = true;
                });
            };

            _mediaPlayer.Stopped += (_, _) =>
            {
                System.Windows.Application.Current?.Dispatcher.Invoke(() =>
                {
                    IsPlaying = false;
                    IsPaused = false;
                    _positionTimer.Stop();
                });
            };

            _mediaPlayer.EndReached += (_, _) =>
            {
                System.Windows.Application.Current?.Dispatcher.Invoke(() =>
                {
                    IsPlaying = false;
                    _positionTimer.Stop();
                });
            };

            _mediaPlayer.EncounteredError += (_, _) =>
            {
                System.Windows.Application.Current?.Dispatcher.Invoke(() =>
                {
                    SetError("Playback error occurred. The stream may be unavailable.");
                    IsPlaying = false;
                    _positionTimer.Stop();
                });
            };

            _mediaPlayer.Volume = (int)Volume;
        }

        private void PositionTimer_Tick(object? sender, EventArgs e)
        {
            if (_mediaPlayer == null) return;

            if (_mediaPlayer.Length > 0)
            {
                IsLiveStream = false;
                Position = _mediaPlayer.Position * 100;
                CurrentTime = TimeSpan.FromMilliseconds(_mediaPlayer.Time);
                TotalTime = TimeSpan.FromMilliseconds(_mediaPlayer.Length);
            }
            else
            {
                IsLiveStream = true;
                CurrentTime = TimeSpan.FromMilliseconds(_mediaPlayer.Time);
            }
        }

        public void Play(string url, string title)
        {
            if (_libVlc == null || _mediaPlayer == null) return;

            Title = title;
            StreamUrl = url;
            ErrorMessage = null;

            using var media = new Media(_libVlc, new Uri(url));
            _mediaPlayer.Play(media);
        }

        [RelayCommand]
        private void TogglePlayPause()
        {
            if (_mediaPlayer == null) return;

            if (_mediaPlayer.IsPlaying)
                _mediaPlayer.Pause();
            else
                _mediaPlayer.Play();
        }

        [RelayCommand]
        private void Stop()
        {
            if (_mediaPlayer == null) return;
            _positionTimer.Stop();

            // Stop must be called from a thread pool thread
            System.Threading.ThreadPool.QueueUserWorkItem(_ => _mediaPlayer.Stop());
        }

        [RelayCommand]
        private void ToggleMute()
        {
            if (_mediaPlayer == null) return;
            _mediaPlayer.ToggleMute();
            IsMuted = _mediaPlayer.Mute;
        }

        partial void OnVolumeChanged(double value)
        {
            if (_mediaPlayer != null)
            {
                _mediaPlayer.Volume = (int)value;
                if (value > 0 && IsMuted)
                {
                    _mediaPlayer.Mute = false;
                    IsMuted = false;
                }
            }
        }

        [RelayCommand]
        private void Seek(double position)
        {
            if (_mediaPlayer == null || IsLiveStream) return;
            _mediaPlayer.Position = (float)(position / 100.0);
        }

        [RelayCommand]
        private void SeekForward()
        {
            if (_mediaPlayer == null || IsLiveStream) return;
            _mediaPlayer.Time += 10000; // 10 seconds
        }

        [RelayCommand]
        private void SeekBackward()
        {
            if (_mediaPlayer == null || IsLiveStream) return;
            _mediaPlayer.Time -= 10000; // 10 seconds
        }

        [RelayCommand]
        private void ToggleFullScreen()
        {
            IsFullScreen = !IsFullScreen;
            FullScreenToggled?.Invoke();
        }

        [RelayCommand]
        private void SetAspectRatio(string? ratio)
        {
            if (_mediaPlayer == null) return;
            AspectRatio = ratio ?? string.Empty;
            _mediaPlayer.AspectRatio = string.IsNullOrEmpty(ratio) ? null : ratio;
        }

        [RelayCommand]
        private void Close()
        {
            Stop();
            CloseRequested?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _positionTimer.Stop();

            if (_mediaPlayer != null)
            {
                if (_mediaPlayer.IsPlaying)
                {
                    _mediaPlayer.Stop();
                }
                _mediaPlayer.Dispose();
            }

            _libVlc?.Dispose();
        }
    }
}
