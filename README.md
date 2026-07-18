# Lautstärke-Mixer Widget

Ein einfaches WPF-Widget, das alle aktiven Audio-Sessions (= Prozesse mit Sound)
anzeigt und deren Lautstärke/Mute einzeln steuerbar macht — mit halbtransparentem
Glass-Look.

## Voraussetzungen

- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/download) installiert
- VS Code mit der Extension **C# Dev Kit**

## Ausführen

```bash
cd SimplSoundSlider
dotnet restore
dotnet run
```

Falls du in VS Code debuggen willst: Ordner öffnen, C# Dev Kit erkennt das
Projekt automatisch, dann F5 drücken (ggf. beim ersten Mal "Generate C# assets
for build and debug" bestätigen).

## Struktur

```
SimplSoundSlider/
├── SimplSoundSlider.csproj          # Projektdatei, referenziert NAudio
├── App.xaml / App.xaml.cs     # Anwendungs-Einstiegspunkt
├── MainWindow.xaml            # UI: rahmenloses Fenster, Session-Liste, Slider
├── MainWindow.xaml.cs         # Code-Behind: Blur aktivieren, Sessions refreshen
├── Native/
│   └── AcrylicHelper.cs       # P/Invoke für den Acrylic-Blur-Effekt (Glass-Optik)
├── Services/
│   └── AudioSessionService.cs # Liest Audio-Sessions über NAudio/Core Audio API aus
└── ViewModels/
    └── AudioSessionViewModel.cs # Bindable Volume/Mute pro Prozess
```

## Bekannte Einschränkungen / nächste Schritte

- **Polling statt Events**: Sessions werden alle 2 Sekunden neu eingelesen
  (`DispatcherTimer` in `MainWindow.xaml.cs`). Sauberer wäre ein Callback über
  `IAudioSessionNotification`, das wurde hier bewusst weggelassen um den
  Einstieg einfach zu halten.
- **Kein Prozess-Icon**: aktuell nur der Prozessname als Text. Icons ließen
  sich über `System.Drawing.Icon.ExtractAssociatedIcon(process.MainModule.FileName)`
  nachrüsten und in ein `BitmapSource` konvertieren.
- **Fixe Position unten rechts**: Position wird beim Start berechnet
  (`SystemParameters.WorkArea`), lässt sich aber per Drag verschieben
  (Klick+Halten auf das Fenster).
- **Autostart**: um das Widget dauerhaft im Hintergrund laufen zu lassen,
  am einfachsten eine Verknüpfung in
  `%AppData%\Microsoft\Windows\Start Menu\Programs\Startup` anlegen, die auf
  die gebaute .exe zeigt (`dotnet publish -c Release` erzeugt sie im
  `bin/Release/net8.0-windows/` bzw. `publish/`-Ordner).
- **Liquid-Glass-Feinschliff**: der aktuelle Effekt ist Windows-Acrylic
  (Blur + Tint). Für mehr Tiefe (Lichtreflexe, dynamische Ränder wie bei
  Apples Liquid Glass) müsste man zusätzlich mit einem WPF `Effect`
  (Pixel Shader) arbeiten — das ist deutlich aufwändiger und würde ich erst
  angehen, wenn die Grundfunktion steht.
