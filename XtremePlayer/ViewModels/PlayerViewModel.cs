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
        private readonly object _playerLock = new();
        private bool _disposed;
        private int _playGeneration;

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

        public bool IsSeeking { get; set; }

        public MediaPlayer? MediaPlayer => _mediaPlayer;
        public LibVLC? LibVLC => _libVlc;

        public event Action? FullScreenToggled;
        public event Action? CloseRequested;
        public event Action? MediaEnded;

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

            _mediaPlayer.Playing += OnMediaPlaying;
            _mediaPlayer.Paused += OnMediaPaused;
            _mediaPlayer.Stopped += OnMediaStopped;
            _mediaPlayer.EndReached += OnMediaEndReached;
            _mediaPlayer.EncounteredError += OnMediaEncounteredError;

            _mediaPlayer.Volume = (int)Volume;
        }

        private void RunOnUiThread(Action action)
        {
            if (_disposed) return;

            System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                if (_disposed) return;
                action();
            });
        }

        private void OnMediaPlaying(object? sender, EventArgs e) => RunOnUiThread(() =>
        {
            IsPlaying = true;
            IsPaused = false;
            _positionTimer.Start();
        });

        private void OnMediaPaused(object? sender, EventArgs e) => RunOnUiThread(() =>
        {
            IsPaused = true;
        });

        private void OnMediaStopped(object? sender, EventArgs e)
        {
            int gen = Volatile.Read(ref _playGeneration);
            RunOnUiThread(() =>
            {
                if (gen != Volatile.Read(ref _playGeneration)) return;
                IsPlaying = false;
                IsPaused = false;
                _positionTimer.Stop();
            });
        }

        private void OnMediaEndReached(object? sender, EventArgs e)
        {
            int gen = Volatile.Read(ref _playGeneration);
            RunOnUiThread(() =>
            {
                if (gen != Volatile.Read(ref _playGeneration)) return;
                IsPlaying = false;
                _positionTimer.Stop();
                MediaEnded?.Invoke();
            });
        }

        private void OnMediaEncounteredError(object? sender, EventArgs e)
        {
            int gen = Volatile.Read(ref _playGeneration);
            RunOnUiThread(() =>
            {
                if (gen != Volatile.Read(ref _playGeneration)) return;
                SetError("Playback error occurred. The stream may be unavailable.");
                IsPlaying = false;
                _positionTimer.Stop();
            });
        }

        private void PositionTimer_Tick(object? sender, EventArgs e)
        {
            if (_mediaPlayer == null) return;

            if (_mediaPlayer.Length > 0)
            {
                IsLiveStream = false;
                if (!IsSeeking)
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
            if (_libVlc == null || _mediaPlayer == null || _disposed) return;

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                SetError("Invalid stream URL.");
                return;
            }

            Interlocked.Increment(ref _playGeneration);
            Title = title;
            StreamUrl = url;
            ErrorMessage = null;
            ShowControls = true;
            IsLiveStream = false;
            Position = 0;
            CurrentTime = TimeSpan.Zero;
            TotalTime = TimeSpan.Zero;

            lock (_playerLock)
            {
                if (_disposed || _libVlc == null || _mediaPlayer == null) return;
                using var media = new Media(_libVlc, uri);
                _mediaPlayer.Play(media);
            }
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
        public void Stop()
        {
            if (_mediaPlayer == null || _disposed) return;
            _positionTimer.Stop();

            // Stop must be called off the LibVLC callback thread; lock avoids racing with Dispose()
            var mp = _mediaPlayer;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                lock (_playerLock)
                {
                    if (_disposed || mp != _mediaPlayer) return;
                    mp.Stop();
                }
            });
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
            var length = _mediaPlayer.Length;
            var target = _mediaPlayer.Time + 10000;
            _mediaPlayer.Time = length > 0 ? Math.Min(length, target) : target;
        }

        [RelayCommand]
        private void SeekBackward()
        {
            if (_mediaPlayer == null || IsLiveStream) return;
            _mediaPlayer.Time = Math.Max(0, _mediaPlayer.Time - 10000);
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
            if (IsFullScreen)
            {
                IsFullScreen = false;
                FullScreenToggled?.Invoke();
            }
            CloseRequested?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _positionTimer.Stop();

            lock (_playerLock)
            {
                if (_mediaPlayer != null)
                {
                    _mediaPlayer.Playing -= OnMediaPlaying;
                    _mediaPlayer.Paused -= OnMediaPaused;
                    _mediaPlayer.Stopped -= OnMediaStopped;
                    _mediaPlayer.EndReached -= OnMediaEndReached;
                    _mediaPlayer.EncounteredError -= OnMediaEncounteredError;

                    if (_mediaPlayer.IsPlaying)
                    {
                        _mediaPlayer.Stop();
                    }
                    _mediaPlayer.Dispose();
                    _mediaPlayer = null;
                }

                _libVlc?.Dispose();
                _libVlc = null;
            }
        }
    }
}
