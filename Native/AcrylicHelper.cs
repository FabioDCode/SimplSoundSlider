using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace SimplSoundSlider.Native
{
    /// <summary>
    /// Aktiviert den (undokumentierten, aber seit Win10 stabilen) Acrylic-Blur-Effekt
    /// hinter einem WPF-Fenster ueber SetWindowCompositionAttribute.
    /// Das ist derselbe Mechanismus, den z.B. Windows Terminal / Fluent Design nutzt.
    /// </summary>
    public static class AcrylicHelper
    {
        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        [StructLayout(LayoutKind.Sequential)]
        private struct AccentPolicy
        {
            public AccentState AccentState;
            public int AccentFlags;
            public int GradientColor; // ABGR
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowCompositionAttributeData
        {
            public WindowCompositionAttribute Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        private enum AccentState
        {
            ACCENT_DISABLED = 0,
            ACCENT_ENABLE_GRADIENT = 1,
            ACCENT_ENABLE_TRANSPARENTGRADIENT = 2,
            ACCENT_ENABLE_BLURBEHIND = 3,
            ACCENT_ENABLE_ACRYLICBLURBEHIND = 4,
            ACCENT_INVALID_STATE = 5
        }

        private enum WindowCompositionAttribute
        {
            WCA_ACCENT_POLICY = 19
        }

        /// <summary>
        /// Wendet den Acrylic-Blur auf das gegebene Fenster an.
        /// </summary>
        /// <param name="window">Das Zielfenster (muss bereits ein Handle haben, also nach Loaded aufrufen).</param>
        /// <param name="tintColor">Tint-Farbe des Glases, inkl. Alpha (z.B. #AA1E1E1E fuer dunkles Glas).</param>
        public static void EnableAcrylic(Window window, System.Windows.Media.Color tintColor)
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero)
                throw new InvalidOperationException("Fenster-Handle noch nicht verfuegbar. EnableAcrylic muss nach dem Loaded-Event aufgerufen werden.");

            // Farbe liegt in Windows als ABGR vor, nicht ARGB
            int abgr = (tintColor.A << 24) | (tintColor.B << 16) | (tintColor.G << 8) | tintColor.R;

            var accent = new AccentPolicy
            {
                AccentState = AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND,
                GradientColor = abgr,
                AccentFlags = 0,
                AnimationId = 0
            };

            var accentStructSize = Marshal.SizeOf(accent);
            var accentPtr = Marshal.AllocHGlobal(accentStructSize);

            try
            {
                Marshal.StructureToPtr(accent, accentPtr, false);

                var data = new WindowCompositionAttributeData
                {
                    Attribute = WindowCompositionAttribute.WCA_ACCENT_POLICY,
                    SizeOfData = accentStructSize,
                    Data = accentPtr
                };

                SetWindowCompositionAttribute(hwnd, ref data);
            }
            finally
            {
                Marshal.FreeHGlobal(accentPtr);
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int pvAttribute, int cbAttribute);

        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;

        private enum DwmWindowCornerPreference
        {
            DWMWCP_DEFAULT = 0,
            DWMWCP_DONOTROUND = 1,
            DWMWCP_ROUND = 2,
            DWMWCP_ROUNDSMALL = 3
        }

        /// <summary>
        /// Rundet die echten Fensterecken auf OS-Ebene (Windows 11).
        /// Noetig, weil der Acrylic-Blur sonst das komplette rechteckige
        /// Fenster hinterlegt und die eckige Kante hinter dem XAML-Border
        /// durchscheint.
        /// </summary>
        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateRoundRectRgn(
            int nLeftRect, int nTopRect, int nRightRect, int nBottomRect,
            int nWidthEllipse, int nHeightEllipse);

        [DllImport("user32.dll")]
        private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);

        /// <summary>
        /// Setzt die exakte Fensterform mit eigenem Eckenradius (in Pixeln),
        /// unabhängig vom DWM-Preset.
        /// </summary>
        public static void SetCustomCornerRadius(Window window, int radius)
        {
            var hwnd = new WindowInteropHelper(window).Handle;

            // DPI-Skalierungsfaktor des Fensters ermitteln
            var source = PresentationSource.FromVisual(window);
            double dpiScale = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;

            int width = (int)(window.ActualWidth * dpiScale);
            int height = (int)(window.ActualHeight * dpiScale);
            int scaledRadius = (int)(radius * dpiScale);

            IntPtr region = CreateRoundRectRgn(0, 0, width, height, scaledRadius, scaledRadius);
            SetWindowRgn(hwnd, region, true);
        }
    }
}
