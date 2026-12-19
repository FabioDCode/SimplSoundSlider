using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Media;
using NAudio.CoreAudioApi;

namespace SimplSoundSlider.ViewModels
{
    /// <summary>
    /// Kapselt eine oder mehrere zusammengehörige AudioSessionControls
    /// (z.B. steam.exe + steamwebhelper.exe) unter einem gemeinsamen Regler.
    /// </summary>
    public class AudioSessionViewModel : INotifyPropertyChanged
    {
        private readonly List<AudioSessionControl> _sessions;

        public event PropertyChangedEventHandler? PropertyChanged;

        public string GroupKey { get; }
        public string DisplayName { get; }
        public ImageSource? IconSource { get; }

        public AudioSessionViewModel(string groupKey, IEnumerable<AudioSessionControl> sessions, string displayName, ImageSource? iconSource)
        {
            GroupKey = groupKey;
            _sessions = sessions.ToList();
            DisplayName = displayName;
            IconSource = iconSource;
        }

        public float Volume
        {
            get => _sessions[0].SimpleAudioVolume.Volume;
            set
            {
                var clamped = value < 0f ? 0f : value > 1f ? 1f : value;
                foreach (var session in _sessions)
                    session.SimpleAudioVolume.Volume = clamped;
                OnPropertyChanged(nameof(Volume));
            }
        }

        public bool IsMuted
        {
            get => _sessions[0].SimpleAudioVolume.Mute;
            set
            {
                foreach (var session in _sessions)
                    session.SimpleAudioVolume.Mute = value;
                OnPropertyChanged(nameof(IsMuted));
            }
        }

        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        
        public IReadOnlyList<AudioSessionControl> Sessions => _sessions;

        public void UpdateSessions(IEnumerable<AudioSessionControl> sessions)
        {
            _sessions.Clear();
            _sessions.AddRange(sessions);
            OnPropertyChanged(nameof(Volume));
            OnPropertyChanged(nameof(IsMuted));
        }
    }
}