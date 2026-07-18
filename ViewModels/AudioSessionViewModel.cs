using System.ComponentModel;
using NAudio.CoreAudioApi;
using System.Windows.Media;

namespace SimplSoundSlider.ViewModels
{
    /// <summary>
    /// Kapselt eine einzelne AudioSessionControl (= ein laufender Prozess mit Sound)
    /// und macht Volume/Mute als bindbare Properties für den Slider im UI verfügbar.
    /// </summary>
    public class AudioSessionViewModel : INotifyPropertyChanged
    {
        private readonly AudioSessionControl _session;

        public event PropertyChangedEventHandler? PropertyChanged;

        public uint ProcessId { get; }
        public string DisplayName { get; }

        public ImageSource? IconSource { get; }

        public AudioSessionViewModel(AudioSessionControl session, string displayName, ImageSource? iconSource)
        {
            _session = session;
            DisplayName = displayName;
            ProcessId = session.GetProcessID;
            IconSource = iconSource;
        }

        /// <summary>Lautstärke 0.0 - 1.0, direkt an den Slider gebunden.</summary>
        public float Volume
        {
            get => _session.SimpleAudioVolume.Volume;
            set
            {
                var clamped = value < 0f ? 0f : value > 1f ? 1f : value;
                _session.SimpleAudioVolume.Volume = clamped;
                OnPropertyChanged(nameof(Volume));
            }
        }

        public bool IsMuted
        {
            get => _session.SimpleAudioVolume.Mute;
            set
            {
                _session.SimpleAudioVolume.Mute = value;
                OnPropertyChanged(nameof(IsMuted));
            }
        }

        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
