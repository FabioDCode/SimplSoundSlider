using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using SimplSoundSlider.ViewModels;

namespace SimplSoundSlider.Services
{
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
            catch
            {
                return result;
            }

            var sessions = device.AudioSessionManager.Sessions;

            // Sessions nach Gruppen-Schlüssel (z.B. gemeinsamer Installationsordner) sammeln
            var groups = new Dictionary<string, List<AudioSessionControl>>();

            for (int i = 0; i < sessions.Count; i++)
            {
                var session = sessions[i];
                if (session.State == AudioSessionState.AudioSessionStateExpired)
                    continue;

                string groupKey = ResolveGroupKey(session);

                if (!groups.TryGetValue(groupKey, out var list))
                {
                    list = new List<AudioSessionControl>();
                    groups[groupKey] = list;
                }
                list.Add(session);
            }

            foreach (var (groupKey, groupedSessions) in groups)
            {
                var (displayName, icon) = ResolveGroupInfo(groupedSessions[0], groupKey);
                result.Add(new AudioSessionViewModel(groupKey, groupedSessions, displayName, icon));
            }

            return result;
        }

        private static string ResolveGroupKey(AudioSessionControl session)
        {
            try
            {
                uint pid = session.GetProcessID;
                if (pid == 0)
                    return "system-sounds";

                using var process = Process.GetProcessById((int)pid);
                string? exeDir = SafeGetDirectory(process);
                if (exeDir == null)
                    return process.ProcessName;

                // Elternkette hochlaufen, solange die Eltern aus demselben Ordner stammen
                uint currentPid = pid;
                string rootDir = exeDir;
                var visited = new HashSet<uint> { pid };

                while (true)
                {
                    uint? parentPid = GetParentProcessId(currentPid);
                    if (parentPid == null || parentPid == 0 || !visited.Add(parentPid.Value))
                        break;

                    Process? parentProcess = null;
                    try { parentProcess = Process.GetProcessById((int)parentPid.Value); }
                    catch { break; }

                    string? parentDir = SafeGetDirectory(parentProcess);
                    if (parentDir == null || !string.Equals(parentDir, rootDir, StringComparison.OrdinalIgnoreCase))
                        break;

                    currentPid = parentPid.Value;
                }

                return rootDir; // Ordnerpfad als Gruppen-Schlüssel
            }
            catch
            {
                return Guid.NewGuid().ToString(); // Fallback: eigene Gruppe
            }
        }

        private static (string displayName, System.Windows.Media.ImageSource? icon) ResolveGroupInfo(AudioSessionControl representativeSession, string groupKey)
        {
            try
            {
                uint pid = representativeSession.GetProcessID;
                if (pid == 0)
                    return ("System-Sounds", null);

                using var process = Process.GetProcessById((int)pid);

                // Bevorzugt den kürzesten Prozessnamen in der Gruppe als "Haupt"-Namen anzeigen
                // (meist ist das die Haupt-.exe, z.B. "steam" statt "steamwebhelper")
                string name = string.IsNullOrWhiteSpace(representativeSession.DisplayName)
                    ? process.ProcessName
                    : representativeSession.DisplayName;

                var icon = ExtractIcon(process);
                return (name, icon);
            }
            catch
            {
                return ("Unbekannt", null);
            }
        }

        private static string? SafeGetDirectory(Process? process)
        {
            try
            {
                var path = process?.MainModule?.FileName;
                return string.IsNullOrEmpty(path) ? null : Path.GetDirectoryName(path);
            }
            catch
            {
                return null; // z.B. Zugriff verweigert bei System-Prozessen
            }
        }

        private static uint? GetParentProcessId(uint processId)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    $"SELECT ParentProcessId FROM Win32_Process WHERE ProcessId = {processId}");

                foreach (ManagementObject obj in searcher.Get())
                    return (uint)obj["ParentProcessId"];
            }
            catch
            {
                // ignorieren, dann bleibt die Gruppe eben klein
            }
            return null;
        }

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        private static System.Windows.Media.ImageSource? ExtractIcon(Process process)
        {
            try
            {
                var path = process.MainModule?.FileName;
                if (string.IsNullOrEmpty(path))
                    return null;

                using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
                if (icon == null)
                    return null;

                using var bitmap = icon.ToBitmap();
                IntPtr hBitmap = bitmap.GetHbitmap();

                try
                {
                    return System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                        hBitmap, IntPtr.Zero, System.Windows.Int32Rect.Empty,
                        System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                }
                finally
                {
                    DeleteObject(hBitmap);
                }
            }
            catch
            {
                return null;
            }
        }
    }
}