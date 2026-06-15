# TrayBrightnessControl

A lightweight Windows 11 system tray app for controlling monitor brightness - like EarTrumpet, but for displays.

![.NET 9](https://img.shields.io/badge/.NET-9.0-purple)
![Windows](https://img.shields.io/badge/platform-Windows%2011-blue)

## Features

- **System tray icon** - lives in the taskbar, click to open
- **Master slider** - controls all monitors at once
- **Per-monitor sliders** - independent brightness for each display
- **Quick presets** - 0%, 25%, 50%, 75%, 100% with one click
- **DDC/CI** - controls real hardware brightness, not a software overlay
- **Multi-monitor** - supports any number of connected displays

## Requirements

- Windows 10/11
- .NET 9 Runtime ([download](https://dotnet.microsoft.com/download/dotnet/9.0))
- Monitors with DDC/CI support (most modern monitors via HDMI/DisplayPort)

## Install

Download the latest release from [Releases](../../releases) - extract and run `BrightnessControl.exe`.

## Build from source

```
dotnet build -c Release
```

The output will be in `bin/Release/net9.0-windows/`.

## Publish as single file

```
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Notes

- Some monitors may not support DDC/CI (older models, or those connected via certain adapters/converters)
- The app uses the Windows Monitor Configuration API (`dxva2.dll`) for hardware brightness control

## License

MIT
