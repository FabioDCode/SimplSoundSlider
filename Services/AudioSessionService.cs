using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NAudio.CoreAudioApi;
using SimplSoundSlider.ViewModels;
using NAudio.CoreAudioApi.Interfaces;

namespace SimplSoundSlider.Services
{
    public class AudioSessionService
    {
        private const string SystemSoundsKey = "system-sounds";

        private static readonly string WindowsDirectory =
            Environment.GetFolderPath(Environment.SpecialFolder.Windows);

        private readonly MMDeviceEnumerator _enumerator = new();

        public List<AudioSessionViewModel> GetActiveSessions()
        {
            var result = new List<AudioSessionViewModel>();

            MMDevice device;
            try
            {
                device = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            }
            catch
            {
                return result;
            }

            var sessions = device.AudioSessionManager.Sessions;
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
                var (displayName, icon) = ResolveGroupInfo(groupedSessions, groupKey);
                result.Add(new AudioSessionViewModel(groupKey, groupedSessions, displayName, icon));
            }

            return result;
        }

        /// <summary>
        /// Gruppen-Schlüssel = Ordner der Wurzel-Anwendung. Läuft die Elternkette hoch,
        /// solange der Ordner des Elternprozesses derselbe oder ein übergeordneter Ordner ist
        /// (z.B. steam\bin\cef\...\steamwebhelper.exe -> steam\steam.exe).
        /// </summary>
        private static string ResolveGroupKey(AudioSessionControl session)
        {
            try
            {
                uint pid = session.GetProcessID;
                if (pid == 0)
                    return SystemSoundsKey;

                using var process = Process.GetProcessById((int)pid);
                string? rootDir = SafeGetDirectory(process);
                if (rootDir == null)
                    return process.ProcessName;

                uint currentPid = pid;
                var visited = new HashSet<uint> { pid };

                while (true)
                {
                    uint? parentPid = GetParentProcessId(currentPid);
                    if (parentPid is null or 0 || !visited.Add(parentPid.Value))
                        break;

                    string? parentDir;
                    try
                    {
                        using var parentProcess = Process.GetProcessById((int)parentPid.Value);
                        parentDir = SafeGetDirectory(parentProcess);
                    }
                    catch
                    {
                        break; // Elternprozess existiert nicht mehr
                    }

                    if (parentDir == null
                        || IsExcludedDirectory(parentDir)
                        || !IsSameOrParentDirectory(parentDir, rootDir))
                        break;

                    rootDir = parentDir;
                    currentPid = parentPid.Value;
                }

                return rootDir;
            }
            catch
            {
                return Guid.NewGuid().ToString(); // Fallback: eigene Gruppe
            }
        }

        private static (string displayName, ImageSource? icon) ResolveGroupInfo(
            List<AudioSessionControl> sessions, string groupKey)
        {
            if (groupKey == SystemSoundsKey)
                return ("System-Sounds", null);

            // Session mit dem kürzesten Prozessnamen als Repräsentant
            // (meist die Haupt-.exe, z.B. "steam" statt "steamwebhelper")
            AudioSessionControl? best = null;
            string? bestName = null;

            foreach (var session in sessions)
            {
                string? name = TryGetProcessName(session);
                if (name != null && (bestName == null || name.Length < bestName.Length))
                {
                    best = session;
                    bestName = name;
                }
            }

            if (best == null || bestName == null)
                return ("Unbekannt", null);

            try
            {
                using var process = Process.GetProcessById((int)best.GetProcessID);
                string name = string.IsNullOrWhiteSpace(best.DisplayName) ? bestName : best.DisplayName;
                return (name, ExtractIcon(process));
            }
            catch
            {
                return (bestName, null);
            }
        }

        private static string? TryGetProcessName(AudioSessionControl session)
        {
            try
            {
                using var process = Process.GetProcessById((int)session.GetProcessID);
                return process.ProcessName;
            }
            catch
            {
                return null;
            }
        }

        private static bool IsExcludedDirectory(string dir) =>
            string.Equals(Path.GetPathRoot(dir), dir, StringComparison.OrdinalIgnoreCase)
            || IsSameOrParentDirectory(WindowsDirectory, dir);

        /// <summary>True, wenn <paramref name="parentDir"/> gleich oder Vorfahre von <paramref name="childDir"/> ist.</summary>
        private static bool IsSameOrParentDirectory(string parentDir, string childDir)
        {
            string parent = Path.TrimEndingDirectorySeparator(parentDir);
            string child = Path.TrimEndingDirectorySeparator(childDir);

            return string.Equals(parent, child, StringComparison.OrdinalIgnoreCase)
                || child.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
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
                {
                    using (obj)
                        return (uint)obj["ParentProcessId"];
                }
            }
            catch
            {
                // ignorieren, dann bleibt die Gruppe eben klein
            }
            return null;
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

                using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
                if (icon == null)
                    return null;

                using var bitmap = icon.ToBitmap();
                IntPtr hBitmap = bitmap.GetHbitmap();

                try
                {
                    BitmapSource source = Imaging.CreateBitmapSourceFromHBitmap(
                        hBitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    source.Freeze(); // threadübergreifend nutzbar
                    return source;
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
