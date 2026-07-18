# SimplSoundSlider

A lightweight, always-on-top desktop widget for Windows that gives you a modern, glass-styled per-application volume mixer — right on your desktop, without opening the native Windows volume mixer.

![Platform](https://img.shields.io/badge/platform-Windows%2011-blue)
![.NET](https://img.shields.io/badge/.NET-8.0-purple)

## Features

- **Per-process volume control** — every running application currently playing audio shows up as its own slider, backed by the Windows Core Audio API (the same API the native Windows volume mixer uses).
- **Mute toggle per app** — click the speaker icon next to any app to mute/unmute it individually.
- **App icons** — each entry shows the actual icon extracted from the process executable.
- **Glass/Acrylic look** — frameless, semi-transparent window with an Apple-inspired circular slider design.
- **Drag to reposition** — click and drag the title bar to move the widget anywhere on screen.
- **Auto-hide on fullscreen** — optional checkbox that automatically hides the widget while a fullscreen application (e.g. a game) is in focus, and brings it back when you switch away.
- **Minimize to taskbar** — standard Windows minimize behavior via the taskbar.
- **Live refresh** — the session list updates automatically as applications start or stop playing audio, without disrupting a slider you're currently dragging.

## Tech Stack

| Purpose | Technology |
|---|---|
| UI framework | WPF (.NET 8) |
| Audio session access | [NAudio](https://github.com/naudio/NAudio) (wraps the Windows Core Audio / WASAPI API) |
| Icon extraction | `System.Drawing.Common` |
| Glass/blur effect | Native P/Invoke to `user32.dll` (`SetWindowCompositionAttribute`) |
| Fullscreen detection | Native P/Invoke to `user32.dll` (`GetForegroundWindow`, `GetWindowRect`, `GetClassName`) |

## Prerequisites

- Windows 10 or 11 (some visual features, like automatic corner rounding, are Windows 11 only)
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- A code editor — [VS Code](https://code.visualstudio.com/) with the **C# Dev Kit** extension works well, or Visual Studio

## Getting Started

Clone the repository and restore dependencies:

```bash
git clone https://github.com/<your-username>/SimplSoundSlider.git
cd SimplSoundSlider
dotnet restore
```

Run it directly:

```bash
dotnet run
```

## Building a Standalone Executable

To create a `.exe` you can pin to your desktop or taskbar without needing `dotnet run`:

```bash
dotnet publish -c Release -o publish
```

The resulting executable will be at `publish/SimplSoundSlider.exe`. You can then right-click it and **Create shortcut** to place it on your desktop, or drop that shortcut into `shell:startup` (open via `Win + R`) to have it launch automatically on login.

If you want a fully self-contained build that doesn't require .NET installed on the target machine:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

## Project Structure

```
SimplSoundSlider/
├── SimplSoundSlider.csproj      # Project file, references NAudio
├── App.xaml / App.xaml.cs       # Application entry point
├── MainWindow.xaml              # UI: frameless window, session list, sliders, controls
├── MainWindow.xaml.cs           # Code-behind: session refresh, drag handling, fullscreen auto-hide
├── Native/
│   ├── AcrylicHelper.cs         # P/Invoke wrapper for the acrylic blur effect
│   └── FullscreenDetector.cs    # Detects whether a fullscreen app currently has focus
├── Services/
│   └── AudioSessionService.cs   # Enumerates active audio sessions via NAudio/Core Audio API
└── ViewModels/
    └── AudioSessionViewModel.cs # Bindable Volume/Mute/Icon per audio session
```

## How It Works

Windows exposes per-application audio control through the **Windows Core Audio API** (WASAPI), specifically via `IAudioSessionManager2`. Every application currently outputting sound registers an *audio session* with the OS. `AudioSessionService` enumerates these sessions each refresh cycle, matches each one to its owning process (for the display name and icon), and wraps it in an `AudioSessionViewModel` that exposes bindable `Volume` and `IsMuted` properties. Changing these properties writes straight through to `ISimpleAudioVolume`, which is exactly what the built-in Windows volume mixer does under the hood.

The window itself uses `WindowStyle="None"` with `AllowsTransparency="True"` to achieve the frameless, semi-transparent glass look, styled with custom WPF templates for the sliders (circular thumb, thin rounded track) and scrollbar (thin, minimal, semi-transparent).

## Known Limitations

- Session refresh is polling-based (every 2 seconds) rather than event-driven — a small trade-off for simplicity. A more efficient approach would subscribe to `IAudioSessionNotification` callbacks.
- Corner rounding via `DWMWA_WINDOW_CORNER_PREFERENCE` only works on Windows 11; on Windows 10 the window corners will appear square.
- Fullscreen detection is a heuristic based on window size matching the screen resolution — it may not catch every edge case (e.g. borderless windowed mode in some games).

## License

Add your preferred license here (e.g. MIT) if you plan to make this repository public.
