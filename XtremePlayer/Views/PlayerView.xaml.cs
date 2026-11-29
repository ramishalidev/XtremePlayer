using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using XtremePlayer.ViewModels;

namespace XtremePlayer.Views
{
    public partial class PlayerView : UserControl
    {
        private readonly DispatcherTimer _hideControlsTimer;
        private PlayerViewModel? _subscribedVm;

        public PlayerView()
        {
            InitializeComponent();

            _hideControlsTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3)
            };
            _hideControlsTimer.Tick += (_, _) =>
            {
                if (DataContext is PlayerViewModel pvm && pvm.IsPlaying && !pvm.IsChannelDrawerOpen)
                {
                    pvm.ShowControls = false;
                }
                _hideControlsTimer.Stop();
            };

            Loaded += PlayerView_Loaded;
            Unloaded += PlayerView_Unloaded;
            DataContextChanged += PlayerView_DataContextChanged;
            IsVisibleChanged += PlayerView_IsVisibleChanged;
        }

        private void AttachMediaPlayer()
        {
            if (DataContext is PlayerViewModel vm)
            {
                if (!ReferenceEquals(_subscribedVm, vm))
                {
                    if (_subscribedVm != null)
                        _subscribedVm.PropertyChanged -= ViewModel_PropertyChanged;
                    _subscribedVm = vm;
                    _subscribedVm.PropertyChanged += ViewModel_PropertyChanged;
                }

                if (vm.MediaPlayer != null && !ReferenceEquals(VideoView.MediaPlayer, vm.MediaPlayer))
                {
                    VideoView.MediaPlayer = vm.MediaPlayer;
                }
            }
            else
            {
                if (_subscribedVm != null)
                {
                    _subscribedVm.PropertyChanged -= ViewModel_PropertyChanged;
                    _subscribedVm = null;
                }
                VideoView.MediaPlayer = null;
            }
        }

        private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PlayerViewModel.MediaPlayer))
            {
                AttachMediaPlayer();
            }
        }

        private void WakeControls()
        {
            if (DataContext is PlayerViewModel vm)
            {
                if (!vm.ShowControls)
                    vm.ShowControls = true;
                _hideControlsTimer.Stop();
                _hideControlsTimer.Start();
            }
        }

        private void PlayerView_Loaded(object sender, RoutedEventArgs e)
        {
            AttachMediaPlayer();
            WakeControls();
        }

        private void PlayerView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            AttachMediaPlayer();
            WakeControls();
        }

        private void PlayerView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (IsVisible)
            {
                AttachMediaPlayer();
                WakeControls();
            }
            else
            {
                _hideControlsTimer.Stop();
            }
        }

        private void PlayerView_Unloaded(object sender, RoutedEventArgs e)
        {
            _hideControlsTimer.Stop();
            if (_subscribedVm != null)
            {
                _subscribedVm.PropertyChanged -= ViewModel_PropertyChanged;
                _subscribedVm = null;
            }
            VideoView.MediaPlayer = null;
        }

        private void PlayerView_MouseMove(object sender, MouseEventArgs e)
        {
            WakeControls();
        }

        private void PlayerView_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            WakeControls();
            if (DataContext is PlayerViewModel vm &&
                !(e.OriginalSource is DependencyObject source && IsInsideControl<Slider>(source)))
            {
                vm.Volume = Math.Clamp(vm.Volume + (e.Delta > 0 ? 5 : -5), 0, 100);
                e.Handled = true;
            }
        }

        private void PlayerView_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            WakeControls();

            if (e.ClickCount != 2) return;

            if (e.OriginalSource is DependencyObject source &&
                (IsInsideControl<ButtonBase>(source) || IsInsideControl<Slider>(source)))
            {
                return;
            }

            if (DataContext is PlayerViewModel vm)
            {
                vm.ToggleFullScreenCommand.Execute(null);
                e.Handled = true;
            }
        }

        private static bool IsInsideControl<T>(DependencyObject element) where T : DependencyObject
        {
            DependencyObject? current = element;
            while (current != null)
            {
                if (current is T) return true;
                current = VisualTreeHelper.GetParent(current);
            }
            return false;
        }

        private void ProgressSlider_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is PlayerViewModel vm)
            {
                vm.IsSeeking = true;
            }
        }

        private void ProgressSlider_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is PlayerViewModel vm && sender is Slider slider)
            {
                vm.SeekCommand.Execute(slider.Value);
                vm.IsSeeking = false;
            }
        }

        private void ProgressSlider_LostMouseCapture(object sender, MouseEventArgs e)
        {
            if (DataContext is PlayerViewModel vm)
            {
                vm.IsSeeking = false;
            }
        }

        private void AspectRatioButton_Click(object sender, RoutedEventArgs e)
        {
            var menu = new ContextMenu
            {
                Background = TryFindResource("CardBrush") as Brush ?? new SolidColorBrush(Color.FromRgb(0x1A, 0x21, 0x30)),
                BorderBrush = TryFindResource("BorderBrush") as Brush ?? new SolidColorBrush(Color.FromRgb(0x26, 0x30, 0x44)),
                Foreground = TryFindResource("TextPrimaryBrush") as Brush ?? Brushes.White,
                PlacementTarget = AspectRatioButton,
                Placement = PlacementMode.Bottom
            };

            var ratios = new[] { ("Default", ""), ("16:9", "16:9"), ("4:3", "4:3"), ("1:1", "1:1"), ("16:10", "16:10"), ("21:9", "21:9") };
            foreach (var (name, ratio) in ratios)
            {
                var item = new MenuItem { Header = name, Foreground = Brushes.White };
                var r = ratio;
                item.Click += (_, _) =>
                {
                    if (DataContext is PlayerViewModel vm)
                        vm.SetAspectRatioCommand.Execute(r);
                };
                menu.Items.Add(item);
            }

            menu.IsOpen = true;
        }

        private void TracksButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not PlayerViewModel vm) return;

            var menu = new ContextMenu
            {
                PlacementTarget = TracksButton,
                Placement = PlacementMode.Bottom
            };

            var audioTracks = vm.GetAudioTracks();
            var audioHeader = new MenuItem { Header = "Audio Tracks", IsEnabled = false };
            menu.Items.Add(audioHeader);
            if (audioTracks.Count == 0)
            {
                menu.Items.Add(new MenuItem { Header = "  (None)", IsEnabled = false });
            }
            else
            {
                foreach (var (id, name, isCurrent) in audioTracks)
                {
                    var item = new MenuItem
                    {
                        Header = isCurrent ? $"✓ {name}" : $"   {name}",
                        Foreground = isCurrent ? Brushes.White : (TryFindResource("TextSecondaryBrush") as Brush ?? Brushes.LightGray)
                    };
                    var tid = id;
                    item.Click += (_, _) => vm.SetAudioTrack(tid);
                    menu.Items.Add(item);
                }
            }

            menu.Items.Add(new Separator());

            var subTracks = vm.GetSubtitleTracks();
            var subHeader = new MenuItem { Header = "Subtitles", IsEnabled = false };
            menu.Items.Add(subHeader);
            if (subTracks.Count == 0)
            {
                menu.Items.Add(new MenuItem { Header = "  (None)", IsEnabled = false });
            }
            else
            {
                foreach (var (id, name, isCurrent) in subTracks)
                {
                    var item = new MenuItem
                    {
                        Header = isCurrent ? $"✓ {name}" : $"   {name}",
                        Foreground = isCurrent ? Brushes.White : (TryFindResource("TextSecondaryBrush") as Brush ?? Brushes.LightGray)
                    };
                    var sid = id;
                    item.Click += (_, _) => vm.SetSubtitleTrack(sid);
                    menu.Items.Add(item);
                }
            }

            menu.IsOpen = true;
        }

        private void ChannelDrawer_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is PlayerViewModel vm && (sender as ListBox)?.SelectedItem is Models.Channel ch)
            {
                vm.SelectDrawerChannelCommand.Execute(ch);
                e.Handled = true;
            }
        }

        private void ChannelDrawer_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && DataContext is PlayerViewModel vm && (sender as ListBox)?.SelectedItem is Models.Channel ch)
            {
                vm.SelectDrawerChannelCommand.Execute(ch);
                e.Handled = true;
            }
        }
    }
}
