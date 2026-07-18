using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace SimplSoundSlider.Native
{
    /// <summary>
    /// Prüft, ob das gerade aktive (Vordergrund-)Fenster den kompletten
    /// Bildschirm einnimmt (typisches Verhalten von Spielen/Vollbild-Apps).
    /// </summary>
    public static class FullscreenDetector
    {
         [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);

        private const int SM_CXSCREEN = 0;
        private const int SM_CYSCREEN = 1;

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        /// <summary>
        /// True, wenn das aktive Vordergrundfenster (nicht unser eigenes)
        /// die komplette Bildschirmfläche einnimmt.
        /// </summary>
        public static bool IsForegroundWindowFullscreen(Window ownWindow)
        {
            IntPtr foreground = GetForegroundWindow();
            if (foreground == IntPtr.Zero)
                return false;

            IntPtr ownHandle = new WindowInteropHelper(ownWindow).Handle;
            if (foreground == ownHandle)
                return false;

            var classNameBuilder = new System.Text.StringBuilder(256);
            GetClassName(foreground, classNameBuilder, classNameBuilder.Capacity);
            string className = classNameBuilder.ToString();

            if (className is "Progman" or "WorkerW" or "Shell_TrayWnd")
                return false;

            if (!GetWindowRect(foreground, out Rect rect))
                return false;

            int width = rect.Right - rect.Left;
            int height = rect.Bottom - rect.Top;

            int screenWidth = GetSystemMetrics(SM_CXSCREEN);
            int screenHeight = GetSystemMetrics(SM_CYSCREEN);

            return width >= screenWidth && height >= screenHeight;
        }
    }
}