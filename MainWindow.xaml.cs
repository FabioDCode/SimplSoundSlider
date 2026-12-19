using System;
using System.Linq;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SimplSoundSlider.Native;
using SimplSoundSlider.Services;
using SimplSoundSlider.ViewModels;

namespace SimplSoundSlider
{
    public partial class MainWindow : Window
    {
        private readonly AudioSessionService _audioService = new();
        private readonly ObservableCollection<AudioSessionViewModel> _sessions = new();
        private readonly DispatcherTimer _refreshTimer;
        private DispatcherTimer? _fullscreenCheckTimer;
        private const double HeaderHeight = 74;
        private const double ItemHeight = 92;
        private const double MinWindowHeight = 120;
        private const double MaxWindowHeight = 600;
        private bool _isDragging;
        public MainWindow()
        {
            InitializeComponent();
            SessionsList.ItemsSource = _sessions;

            Left = SystemParameters.WorkArea.Width - Width - 20;
            Top = SystemParameters.WorkArea.Height - Height - 20;

            ClampToScreen();

            _refreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(2)
            };
            _refreshTimer.Tick += (_, _) => RefreshSessions();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            RefreshSessions();
            _refreshTimer.Start();
        }

        private void RefreshSessions()
        {
            if (Mouse.LeftButton == MouseButtonState.Pressed)
                return;

            var fresh = _audioService.GetActiveSessions();
            var freshKeys = fresh.Select(f => f.GroupKey).ToHashSet();

            for (int i = _sessions.Count - 1; i >= 0; i--)
                if (!freshKeys.Contains(_sessions[i].GroupKey))
                    _sessions.RemoveAt(i);

            foreach (var f in fresh)
            {
                var existing = _sessions.FirstOrDefault(s => s.GroupKey == f.GroupKey);
                if (existing == null) _sessions.Add(f);
                else existing.UpdateSessions(f.Sessions);
            }

            UpdateWindowHeight();
        }
        
        // Erlaubt Verschieben des rahmenlosen Fensters per Drag
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState != MouseButtonState.Pressed)
                return;

            _isDragging = true;
            try
            {
                DragMove(); // blockiert, bis die Maustaste losgelassen wird
            }
            finally
            {
                _isDragging = false;
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            _refreshTimer.Stop();
            Close();
        }

        private void AutoHideCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            _fullscreenCheckTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _fullscreenCheckTimer.Tick -= FullscreenCheckTimer_Tick;
            _fullscreenCheckTimer.Tick += FullscreenCheckTimer_Tick;
            _fullscreenCheckTimer.Start();
        }

        private void AutoHideCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            _fullscreenCheckTimer?.Stop();
            if (!IsVisible)
                Show();
        }

        private void FullscreenCheckTimer_Tick(object? sender, EventArgs e)
        {
            if (_isDragging)
                return;
                
            bool fullscreenActive = FullscreenDetector.IsForegroundWindowFullscreen(this);

            if (fullscreenActive && IsVisible)
                Hide();
            else if (!fullscreenActive && !IsVisible)
                Show();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void UpdateWindowHeight()
        {
            double desired = HeaderHeight + (_sessions.Count * ItemHeight);
            double clamped = Math.Max(MinWindowHeight, Math.Min(MaxWindowHeight, desired));

            if (Math.Abs(Height - clamped) < 0.5)
                return;

            Height = clamped;
            ClampToScreen();
        }
        private void ClampToScreen()
        {
            var workArea = SystemParameters.WorkArea;

            if (Top < workArea.Top)
                Top = workArea.Top;

            if (Top + Height > workArea.Bottom)
                Top = workArea.Bottom - Height;

            if (Left < workArea.Left)
                Left = workArea.Left;

            if (Left + Width > workArea.Right)
                Left = workArea.Right - Width;
        }
    }
}
