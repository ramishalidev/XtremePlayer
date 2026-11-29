using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibVLCSharp.Shared;
using XtremePlayer.Models;

namespace XtremePlayer.ViewModels
{
    public partial class PlayerViewModel : BaseViewModel, IDisposable
    {
        private LibVLC? _libVlc;
        private MediaPlayer? _mediaPlayer;
        private readonly DispatcherTimer _positionTimer;
        private readonly object _playerLock = new();
        private readonly SemaphoreSlim _playbackGate = new(1, 1);
        private Task? _initTask;
        private bool _hardwareAcceleration = true;
        private bool _disposed;
        private int _playGeneration;
        private bool _upNextDismissed;
        private Action<Channel>? _channelSwitchCallback;
        private Action? _playNextEpisodeCallback;

        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private string _streamUrl = string.Empty;

        [ObservableProperty]
        private bool _isPlaying;

        [ObservableProperty]
        private bool _isPaused;

        [ObservableProperty]
        private bool _isBuffering;

        [ObservableProperty]
        private string _bufferingText = "Connecting...";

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

        [ObservableProperty]
        private ObservableCollection<Channel> _liveChannels = new();

        [ObservableProperty]
        private Channel? _currentLiveChannel;

        [ObservableProperty]
        private bool _hasLiveChannels;

        [ObservableProperty]
        private bool _isChannelDrawerOpen;

        [ObservableProperty]
        private string _nextEpisodeTitle = string.Empty;

        [ObservableProperty]
        private bool _showUpNextCard;

        [ObservableProperty]
        private string _upNextCountdownText = "Up Next";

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

        public Task EnsureInitializedAsync(bool hardwareAcceleration = true)
        {
            lock (_playerLock)
            {
                if (_initTask != null) return _initTask;
                _hardwareAcceleration = hardwareAcceleration;
                _initTask = Task.Run(() => InitializeInternal(hardwareAcceleration));
                return _initTask;
            }
        }

        public void Initialize(bool hardwareAcceleration = true)
        {
            _ = EnsureInitializedAsync(hardwareAcceleration);
        }

        private void InitializeInternal(bool hardwareAcceleration)
        {
            if (_disposed) return;

            Core.Initialize();

            var libVlc = new LibVLC(
                "--no-osd",
                "--no-snapshot-preview",
                "--network-caching=1000",
                "--live-caching=1000",
                "--http-reconnect");

            var mediaPlayer = new MediaPlayer(libVlc);
            mediaPlayer.Opening += OnMediaOpening;
            mediaPlayer.Buffering += OnMediaBuffering;
            mediaPlayer.Playing += OnMediaPlaying;
            mediaPlayer.Paused += OnMediaPaused;
            mediaPlayer.Stopped += OnMediaStopped;
            mediaPlayer.EndReached += OnMediaEndReached;
            mediaPlayer.EncounteredError += OnMediaEncounteredError;
            mediaPlayer.Volume = (int)Volume;

            lock (_playerLock)
            {
                if (_disposed)
                {
                    mediaPlayer.Dispose();
                    libVlc.Dispose();
                    return;
                }

                _hardwareAcceleration = hardwareAcceleration;
                _libVlc = libVlc;
                _mediaPlayer = mediaPlayer;
            }

            RunOnUiThread(() => OnPropertyChanged(nameof(MediaPlayer)));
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

        private void OnMediaOpening(object? sender, EventArgs e)
        {
            int gen = Volatile.Read(ref _playGeneration);
            RunOnUiThread(() =>
            {
                if (gen != Volatile.Read(ref _playGeneration)) return;
                IsBuffering = true;
                BufferingText = "Connecting...";
            });
        }

        private void OnMediaBuffering(object? sender, MediaPlayerBufferingEventArgs e)
        {
            int gen = Volatile.Read(ref _playGeneration);
            RunOnUiThread(() =>
            {
                if (gen != Volatile.Read(ref _playGeneration)) return;
                if (e.Cache >= 100f)
                {
                    IsBuffering = false;
                }
                else if (!IsPlaying)
                {
                    IsBuffering = true;
                    BufferingText = $"Buffering... {e.Cache:0}%";
                }
            });
        }

        private void OnMediaPlaying(object? sender, EventArgs e)
        {
            int gen = Volatile.Read(ref _playGeneration);
            RunOnUiThread(() =>
            {
                if (gen != Volatile.Read(ref _playGeneration)) return;
                IsBuffering = false;
                IsPlaying = true;
                IsPaused = false;
                _positionTimer.Start();
            });
        }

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
                IsBuffering = false;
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
                IsBuffering = false;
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
                IsBuffering = false;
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

                if (!_upNextDismissed && !string.IsNullOrEmpty(NextEpisodeTitle) && _playNextEpisodeCallback != null)
                {
                    var remaining = TotalTime - CurrentTime;
                    if (remaining.TotalSeconds is > 0 and <= 15)
                    {
                        ShowUpNextCard = true;
                        UpNextCountdownText = $"Next in {(int)Math.Ceiling(remaining.TotalSeconds)}s";
                    }
                    else
                    {
                        ShowUpNextCard = false;
                    }
                }
                else
                {
                    ShowUpNextCard = false;
                }
            }
            else
            {
                IsLiveStream = true;
                ShowUpNextCard = false;
                CurrentTime = TimeSpan.FromMilliseconds(_mediaPlayer.Time);
            }
        }

        public void SetLiveChannelContext(IReadOnlyList<Channel>? channels, Channel? current, Action<Channel>? switchCallback)
        {
            _channelSwitchCallback = switchCallback;
            if (channels != null && channels.Count > 0 && switchCallback != null)
            {
                LiveChannels = new ObservableCollection<Channel>(channels);
                CurrentLiveChannel = current;
                HasLiveChannels = true;
            }
            else
            {
                LiveChannels = new ObservableCollection<Channel>();
                CurrentLiveChannel = null;
                HasLiveChannels = false;
                IsChannelDrawerOpen = false;
            }
        }

        public void SetNextEpisodeContext(string? nextTitle, Action? playNextCallback)
        {
            _playNextEpisodeCallback = playNextCallback;
            NextEpisodeTitle = nextTitle ?? string.Empty;
            _upNextDismissed = false;
            ShowUpNextCard = false;
        }

        public void Play(string url, string title)
        {
            if (_disposed) return;

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                SetError("Invalid stream URL.");
                return;
            }

            int myGen = Interlocked.Increment(ref _playGeneration);
            Title = title;
            StreamUrl = url;
            ErrorMessage = null;
            IsBuffering = true;
            BufferingText = "Connecting...";
            ShowControls = true;
            IsLiveStream = false;
            ShowUpNextCard = false;
            _upNextDismissed = false;
            Position = 0;
            CurrentTime = TimeSpan.Zero;
            TotalTime = TimeSpan.Zero;

            _ = PlayInternalAsync(uri, myGen);
        }

        private async Task PlayInternalAsync(Uri uri, int myGen)
        {
            try
            {
                await EnsureInitializedAsync(_hardwareAcceleration).ConfigureAwait(false);
                if (_disposed || myGen != Volatile.Read(ref _playGeneration)) return;

                // Ensure VideoView attaches MediaPlayer on the UI thread before starting playback
                var dispatcher = System.Windows.Application.Current?.Dispatcher;
                if (dispatcher != null)
                    await dispatcher.InvokeAsync(() => OnPropertyChanged(nameof(MediaPlayer)), DispatcherPriority.Loaded);

                await _playbackGate.WaitAsync().ConfigureAwait(false);
                try
                {
                    if (_disposed || myGen != Volatile.Read(ref _playGeneration) || _libVlc == null || _mediaPlayer == null)
                        return;

                    using var media = new Media(_libVlc, uri);
                    media.AddOption(":no-sub-autodetect");
                    media.AddOption(":network-caching=1000");
                    media.AddOption(":live-caching=1000");
                    media.AddOption(":http-reconnect");
                    if (_hardwareAcceleration)
                        media.AddOption(":avcodec-hw=any");

                    _mediaPlayer.Play(media);
                }
                finally
                {
                    _playbackGate.Release();
                }
            }
            catch (Exception ex)
            {
                if (myGen == Volatile.Read(ref _playGeneration))
                {
                    RunOnUiThread(() =>
                    {
                        IsBuffering = false;
                        SetError($"Playback error: {ex.Message}");
                    });
                }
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
            if (_disposed) return;

            Interlocked.Increment(ref _playGeneration);
            _positionTimer.Stop();
            IsBuffering = false;
            IsPlaying = false;
            IsPaused = false;

            var mp = _mediaPlayer;
            if (mp == null) return;

            _ = Task.Run(async () =>
            {
                await _playbackGate.WaitAsync().ConfigureAwait(false);
                try
                {
                    if (_disposed || mp != _mediaPlayer) return;
                    mp.Stop();
                }
                finally
                {
                    _playbackGate.Release();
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
        private void ToggleChannelDrawer()
        {
            if (!HasLiveChannels) return;
            IsChannelDrawerOpen = !IsChannelDrawerOpen;
        }

        [RelayCommand]
        private void SelectDrawerChannel(Channel? ch)
        {
            if (ch == null || _channelSwitchCallback == null) return;
            CurrentLiveChannel = ch;
            _channelSwitchCallback(ch);
        }

        [RelayCommand]
        public void ZapNextChannel() => ZapChannelOffset(1);

        [RelayCommand]
        public void ZapPreviousChannel() => ZapChannelOffset(-1);

        private void ZapChannelOffset(int delta)
        {
            if (!HasLiveChannels || _channelSwitchCallback == null || LiveChannels.Count == 0) return;

            int currentIndex = CurrentLiveChannel != null ? LiveChannels.IndexOf(CurrentLiveChannel) : -1;
            if (currentIndex < 0 && CurrentLiveChannel != null)
                currentIndex = LiveChannels.ToList().FindIndex(c => c.StreamId == CurrentLiveChannel.StreamId);

            int nextIndex = currentIndex < 0
                ? 0
                : (currentIndex + delta + LiveChannels.Count) % LiveChannels.Count;

            var target = LiveChannels[nextIndex];
            CurrentLiveChannel = target;
            _channelSwitchCallback(target);
        }

        [RelayCommand]
        private void PlayNextNow()
        {
            ShowUpNextCard = false;
            _playNextEpisodeCallback?.Invoke();
        }

        [RelayCommand]
        private void DismissUpNext()
        {
            _upNextDismissed = true;
            ShowUpNextCard = false;
        }

        public IReadOnlyList<(int Id, string Name, bool IsCurrent)> GetAudioTracks()
        {
            if (_mediaPlayer == null) return Array.Empty<(int, string, bool)>();
            int current = _mediaPlayer.AudioTrack;
            return _mediaPlayer.AudioTrackDescription
                .Select(d => (d.Id, d.Name ?? $"Track {d.Id}", d.Id == current))
                .ToList();
        }

        public void SetAudioTrack(int trackId)
        {
            _mediaPlayer?.SetAudioTrack(trackId);
        }

        public IReadOnlyList<(int Id, string Name, bool IsCurrent)> GetSubtitleTracks()
        {
            if (_mediaPlayer == null) return Array.Empty<(int, string, bool)>();
            int current = _mediaPlayer.Spu;
            return _mediaPlayer.SpuDescription
                .Select(d => (d.Id, d.Name ?? $"Subtitle {d.Id}", d.Id == current))
                .ToList();
        }

        public void SetSubtitleTrack(int trackId)
        {
            _mediaPlayer?.SetSpu(trackId);
        }

        [RelayCommand]
        private void Close()
        {
            IsChannelDrawerOpen = false;
            ShowUpNextCard = false;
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

            Interlocked.Increment(ref _playGeneration);
            _positionTimer.Stop();

            bool acquired = _playbackGate.Wait(1000);
            try
            {
                lock (_playerLock)
                {
                    if (_mediaPlayer != null)
                    {
                        _mediaPlayer.Opening -= OnMediaOpening;
                        _mediaPlayer.Buffering -= OnMediaBuffering;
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
            finally
            {
                if (acquired)
                    _playbackGate.Release();
            }
        }
    }
}
