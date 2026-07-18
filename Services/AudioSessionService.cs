using System;
using System.Collections.Generic;
using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using SimplSoundSlider.ViewModels;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SimplSoundSlider.Services
{
    /// <summary>
    /// Liest alle aktuell aktiven Audio-Sessions vom Standard-Ausgabegerät aus.
    /// Jede Session entspricht einem Prozess, der gerade (oder kürzlich) Sound abspielt.
    /// </summary>
    public class AudioSessionService
    {
        private readonly MMDeviceEnumerator _enumerator = new();

        public List<AudioSessionViewModel> GetActiveSessions()
        {
            var result = new List<AudioSessionViewModel>();

            MMDevice? device;
            try
            {
                device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            }
            catch (Exception)
            {
                // Kein Standard-Ausgabegerät verfügbar (z.B. kein Audiogerät angeschlossen)
                return result;
            }

            var sessions = device.AudioSessionManager.Sessions;

            for (int i = 0; i < sessions.Count; i++)
            {
                var session = sessions[i];

                // Sessions ohne aktiven Zustand ignorieren (rein technische/leere Sessions)
                if (session.State == AudioSessionState.AudioSessionStateExpired)
                    continue;

                string displayName = ResolveDisplayName(session);
                ImageSource? icon = null;

                try
                {
                    uint pid = session.GetProcessID;
                    if (pid != 0)
                    {
                        using var process = Process.GetProcessById((int)pid);
                        icon = ExtractIcon(process);
                    }
                }
                catch { /* Prozess evtl. schon beendet — dann kein Icon */ }

                result.Add(new AudioSessionViewModel(session, displayName, icon));
            }

            return result;
        }

        private static string ResolveDisplayName(AudioSessionControl session)
        {
            try
            {
                uint pid = session.GetProcessID;
                if (pid == 0)
                    return "System-Sounds";

                using var process = Process.GetProcessById((int)pid);
                return string.IsNullOrWhiteSpace(session.DisplayName)
                    ? process.ProcessName
                    : session.DisplayName;
            }
            catch
            {
                return "Unbekannt";
            }
        }

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        private static ImageSource? ExtractIcon(Process process)
        {
            try
            {
                var path = process.MainModule?.FileName;
                if (string.IsNullOrEmpty(path))
                    return null;

                using var icon = Icon.ExtractAssociatedIcon(path);
                if (icon == null)
                    return null;

                using var bitmap = icon.ToBitmap();
                IntPtr hBitmap = bitmap.GetHbitmap();

                try
                {
                    return Imaging.CreateBitmapSourceFromHBitmap(
                        hBitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                }
                finally
                {
                    DeleteObject(hBitmap);
                }
            }
            catch
            {
                // Manche Systemprozesse verweigern den Zugriff (Zugriffsrechte) — dann einfach kein Icon
                return null;
            }
        }
    }
}
