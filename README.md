# Haze Media Downloader

**Video, lossless audio and full playlists from 1,750+ sites.** A fast, clean Windows app built with C# and WinUI 3 on top of yt-dlp and FFmpeg, with a Python command-line version for the terminal.

<a href="https://apps.microsoft.com/detail/9PGM0RG90D96"><img height="52" src="https://get.microsoft.com/images/en-us%20dark.svg" alt="Download from the Microsoft Store" /></a>

<a href="https://github.com/aryandas079/Haze_Media_Downloader/releases/latest"><img src="https://img.shields.io/github/v/release/aryandas079/Haze_Media_Downloader?label=release&color=2E7D4F" alt="Latest release" /></a>
<a href="https://github.com/aryandas079/Haze_Media_Downloader/blob/main/LICENSE"><img src="https://img.shields.io/github/license/aryandas079/Haze_Media_Downloader?color=0A74C9" alt="License" /></a>
<img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0A74C9" alt="Windows 10 and 11" />
<img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10" />
<img src="https://img.shields.io/badge/UI-WinUI%203-0A74C9" alt="WinUI 3" />
<a href="https://github.com/aryandas079/Haze_Media_Downloader"><img src="https://img.shields.io/badge/stars-give%20a%20star-C9A400?logo=github&logoColor=white" alt="Give a star" /></a>

<img width="100%" src="https://raw.githubusercontent.com/aryandas079/Haze_Media_Downloader/main/docs/home.png" alt="Haze Media Downloader home screen" />

---

## Features

| | |
|:--|:--|
| **Native Fluent UI** | Built with WinUI 3 on .NET 10. Follows your Windows accent colour. Light, Dark and Tinted themes are remembered between sessions. |
| **1,750+ sites** | A searchable dropdown of every site yt-dlp supports, so you are not limited to one platform. |
| **Video quality** | MP4, MKV, WebM, MOV, AVI and HEVC (H.265), from 144p up to 8K. |
| **Lossless audio** | MP3, WAV, FLAC, M4A, AAC, Opus and OGG, with your choice of bit depth and sample rate (up to 192 kHz). |
| **Playlists** | Download a whole playlist as video or audio with the format you picked. |
| **Smart fallback** | If a resolution or format is not available for a link, the app offers to retry with sensible defaults. |
| **Live download card** | File name, progress, size left, speed, plus Pause, Resume and Cancel. |
| **Library tab** | Browse what you downloaded, open a file, reveal it in Explorer, or delete it with confirmation. |
| **Self-maintaining** | yt-dlp updates itself in the background every 24 hours and FFmpeg is fetched on first run. Both can also be updated by hand from Settings. |
| **Readable errors** | If a download fails, the real yt-dlp log is one click away, with a copy button for bug reports. |

---

## Install

**Microsoft Store (recommended).** Installs in one click and updates automatically.

<a href="https://apps.microsoft.com/detail/9PGM0RG90D96"><img height="48" src="https://get.microsoft.com/images/en-us%20dark.svg" alt="Get Haze Media Downloader from the Microsoft Store" /></a>

**GitHub Releases.** Grab the latest from the [releases page](https://github.com/aryandas079/Haze_Media_Downloader/releases/latest):

| Download | Use it when |
|:--|:--|
| **Portable ZIP** (`HazeMediaDownload-<version>-win-x64.zip`) | You want a portable app. Extract it and run `HazeMediaDownload.exe`. No Python, .NET runtime or certificate setup needed. |
| **MSIX installer** (`HazeMediaDownload_<version>_x64.msix`) | You want to install outside the Microsoft Store. Run `Install_HazeMediaDownload_MSIX.bat` as Administrator. |

Pick the files from the latest release; `<version>` is the release number.

---

## Build from source

**You need:** the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Windows 10 (1809+) or Windows 11 (x64). FFmpeg and ffprobe download themselves on first run if they are not bundled.

```powershell
# build and run
dotnet build HazeMediaDownloader.WinUI3\HazeMediaDownloader.WinUI3.csproj -p:Platform=x64 -c Release
dotnet run --project HazeMediaDownloader.WinUI3\HazeMediaDownloader.WinUI3.csproj -p:Platform=x64 -c Release
```

```powershell
# publish a standalone portable build
dotnet publish HazeMediaDownloader.WinUI3\HazeMediaDownloader.WinUI3.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:Platform=x64 -p:PublishReadyToRun=true -p:WindowsPackageType=None `
  -o .\Release\exe
```

---

## Command-line version

Prefer the terminal? Double-click `run.bat`. It finds a Python install with working SSL, or falls back to a standalone `yt-dlp.exe`. You can also run it directly:

```bash
python download.py
```

---

## Project layout

```text
.
├── HazeMediaDownloader.WinUI3/  WinUI 3 desktop app
│   ├── Services/                DownloaderService.cs: yt-dlp + FFmpeg engine, auto-update, progress parser
│   ├── Assets/                  icons, tiles and supported_sites.txt
│   ├── MainWindow.xaml(.cs)     Downloader, Library, About and Settings views
│   └── Package.appxmanifest     MSIX and Microsoft Store identity
├── download.py                  Python command-line downloader
├── run.bat                      one-click launcher for the CLI
├── docs/                        screenshots
├── PRIVACY.md
└── LICENSE
```

---

## About

Made by **Aryan Das**, an electrical engineering student at NIT Silchar who builds open-source Windows and Android apps.

[GitHub](https://github.com/aryandas079) · [LinkedIn](https://www.linkedin.com/in/iam-aryandas) · [Instagram](https://www.instagram.com/iam_aryandas) · [Privacy policy](PRIVACY.md) · [Third-party notices](THIRD-PARTY.md)

## Disclaimer

This tool is for personal, non-commercial and educational archival use. Respect content creators and copyright law, and follow the terms of service of every platform you download from.
