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
        public MainWindow()
        {
            InitializeComponent();
            SessionsList.ItemsSource = _sessions;

            // Widget standardmäßig unten rechts auf dem Bildschirm platzieren
            Left = SystemParameters.WorkArea.Width - Width - 20;
            Top = SystemParameters.WorkArea.Height - Height - 20;

            // Sessions regelmäßig neu einlesen, da Prozesse jederzeit
            // Sound starten/beenden können (kein Event-basiertes Update hier,
            // bewusst simpel gehalten für den Einstieg)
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
            var freshSessions = _audioService.GetActiveSessions();

            // Neue Sessions hinzufügen, bestehende bleiben unangetastet (kein Neu-Rendern)
            foreach (var fresh in freshSessions)
            {
                bool alreadyThere = _sessions.Any(s => s.ProcessId == fresh.ProcessId);
                if (!alreadyThere)
                    _sessions.Add(fresh);
            }

            // Sessions entfernen, die nicht mehr aktiv sind
            for (int i = _sessions.Count - 1; i >= 0; i--)
            {
                bool stillActive = freshSessions.Any(f => f.ProcessId == _sessions[i].ProcessId);
                if (!stillActive)
                    _sessions.RemoveAt(i);
            }
            UpdateWindowHeight();
        }

        // Erlaubt Verschieben des rahmenlosen Fensters per Drag
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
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

            // Verhindern, dass das Fenster beim Wachsen unten über den Bildschirm hinausragt
            var workArea = SystemParameters.WorkArea;
            if (Top + clamped > workArea.Bottom)
                Top = workArea.Bottom - clamped;

            Height = clamped;
        }
    }
}
