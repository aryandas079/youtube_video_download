
# Haze Media Download

> A clean, fast **Windows Desktop App (C# + WinUI 3)** and **Python CLI** powered by `yt-dlp` and `FFmpeg` to download videos, lossless high-resolution audio, and full playlists from **1,750+ supported websites**.

<p align="center">
  <a href="https://apps.microsoft.com/detail/9PGM0RG90D96">
    <img src="https://get.microsoft.com/images/en-us%20dark.svg"
         alt="Get Media Downloader from Microsoft Store"
         width="220"/>
  </a>
</p>

<p align="center">
  <img src="docs/home.png" alt="Haze Media Download Homepage" width="760"/>
</p>

[![Author](https://img.shields.io/badge/Author-Aryan%20Das-2E6F40?style=for-the-badge)](https://github.com/aryandas079)
[![WinUI 3](https://img.shields.io/badge/UI-C%23%20%2F%20WinUI%203-0078D4?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/windows/apps/winui/winui3/)
[![Engine](https://img.shields.io/badge/Engine-yt--dlp-red?style=for-the-badge)](https://github.com/yt-dlp/yt-dlp)
[![FFmpeg](https://img.shields.io/badge/FFmpeg-Auto--Managed-007808?style=for-the-badge&logo=ffmpeg&logoColor=white)](https://ffmpeg.org/)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20(x64)-555555?style=for-the-badge)](https://www.microsoft.com/windows)

---

## Author & Links

**Aryan Das** — *Creator & Developer*

- **LinkedIn**: [@iam-aryandas](https://www.linkedin.com/in/iam-aryandas)
- **GitHub**: [@aryandas079](https://github.com/aryandas079)
- **Instagram**: [@iam_aryandas](https://www.instagram.com/iam_aryandas)
- **Privacy Policy**: [PRIVACY.md](PRIVACY.md)

---

## Key Features (Windows Desktop App)

- **Clean Fluent UI + System Accent Support**: Built natively with C# and **WinUI 3** (.NET 10, ReadyToRun precompiled). Respects your Windows device accent color across tabs, buttons, and progress indicators.
- **Appearance & Theme Modes (`Settings` Tab)**:
  - **Light**, **Dark**, and **Tinted (System Accent)** themes persisted across sessions.
- **1,750+ Supported Websites (`Other Sites` Dropdown)**:
  - Searchable dropdown populated from `yt-dlp --list-extractors` ([supported_sites.txt](YouTubeDownloader.WinUI3/Assets/supported_sites.txt)) to download from hundreds of video and audio platforms.
- **Format & Quality Customizer**:
  - **Video**: `.mp4`, `.mkv`, `.webm`, `.mov`, `.avi`, `.mp4 (HEVC / H.265)` across **Best Available**, `4320p (8K)`, `2160p (4K)`, `1440p (2K)`, `1080p`, `720p`, `480p`, `360p`, `240p`, and `144p`.
  - **Audio**: `.mp3`, `.wav`, `.flac`, `.m4a`, `.aac`, `.opus`, `.ogg` with configurable **Bit Depth** (`32-bit`, `24-bit`, `16-bit`, `12-bit`) and **Sample Rate** (`192 kHz` down to `22.05 kHz`).
  - **Playlists**: Download entire playlists as Video or Audio using your chosen format settings.
  - **Smart Fallback Prompt**: If a selected resolution or format isn't available for a link, prompts to switch to default settings and retry immediately.
- **Live Download Card**: Shows file name, percentage completion, progress bar, downloaded/remaining size, internet speed, **Pause / Resume** (`--continue`), and **Cancel**.
- **Built-in `Library` Tab**: Browse downloaded media in your folder, **Open** files directly, **Delete** with confirmation, or **Open Folder** in Explorer.
- **Auto-Updating Engines & Diagnostics**:
  - Silent **24-hour background auto-update** for `yt-dlp.exe` stored in `%LocalAppData%\MediaDownloader\tools\` (works in both portable `.exe` and MSIX installs).
  - Automatic `FFmpeg` + `ffprobe` staging/download into `%LocalAppData%\MediaDownloader\tools\`.
  - Manual **Update yt-dlp Now** and **Update FFmpeg Now** buttons in **Settings**.
  - **Download Error Card**: Surfaces actual `yt-dlp` error output with an expandable **Full yt-dlp Log** and a one-click **Copy Log** button.
- **`About` (`i`) Tab**: Short app overview, developer socials, **Star us on GitHub**, and **More Apps by `aryandas` on Microsoft Store**.

---

## Project Structure

```text
youtube_video_download/
├── docs/
│   └── home.png                               # In-app homepage screenshot
│
├── YouTubeDownloader.WinUI3/                  # C# WinUI 3 Desktop App (HazeMediaDownload)
│   ├── Assets/
│   │   ├── app.ico                            # Multi-resolution application icon
│   │   ├── app.png                            # Original logo image
│   │   ├── app_logo.png                       # Transparent blended UI logo
│   │   ├── Square44x44Logo.png                # Transparent MSIX tile assets
│   │   ├── Square150x150Logo.png
│   │   ├── Wide310x150Logo.png
│   │   ├── StoreLogo.png
│   │   ├── SplashScreen.png
│   │   └── supported_sites.txt                # 1,750+ yt-dlp supported sites
│   ├── Services/
│   │   └── DownloaderService.cs               # yt-dlp + FFmpeg engine, auto-update & progress parser
│   ├── App.xaml / App.xaml.cs                 # App entry point & XamlControlsResources
│   ├── MainWindow.xaml / .cs                  # Downloader, Library, About & Settings views + theming
│   ├── Package.appxmanifest                   # MSIX & Microsoft Store identity manifest
│   ├── app.manifest                           # Windows DPI & compatibility manifest
│   └── YouTubeDownloader.WinUI3.csproj
│
├── download.py                                # Python CLI downloader (with standalone yt-dlp fallback)
├── run.bat                                    # Windows 1-click CLI launcher (auto-selects working SSL Python)
├── YouTube_Downloader.bat                     # Alternative Windows 1-click CLI launcher
├── PRIVACY.md                                 # Privacy policy
├── LICENSE
├── .gitignore
└── README.md
```

---


## Installation (End Users)

### Microsoft Store (Recommended)

Download Media Downloader directly from the Microsoft Store for easy installation and automatic application updates.

<a href="https://apps.microsoft.com/detail/9PGM0RG90D96">
  <img src="https://get.microsoft.com/images/en-us%20dark.svg"
       alt="Get Media Downloader from Microsoft Store"
       width="220"/>
</a>

### GitHub Releases

Alternatively, download from [GitHub Releases](https://github.com/aryandas079/youtube_video_download/releases).

1. **Portable ZIP (`HazeMediaDownload-v1.0.2-win-x64.zip`)**:
   - Extract the archive and run `HazeMediaDownload.exe` directly — no Python, .NET runtime, or certificate setup required.

2. **MSIX Installer (`HazeMediaDownload_1.0.2.0_x64.msix`)**:
   - For local installation outside the Microsoft Store, run `Install_HazeMediaDownload_MSIX.bat` as Administrator.

---

## Build & Publish from Source

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (or newer)
- Windows 10 (1809+) or Windows 11 (`x64`)
- `ffmpeg.exe` and `ffprobe.exe` (auto-downloaded on first run if not bundled)

### Build & Run
```powershell
dotnet build YouTubeDownloader.WinUI3\YouTubeDownloader.WinUI3.csproj -p:Platform=x64 -c Release
dotnet run --project YouTubeDownloader.WinUI3\YouTubeDownloader.WinUI3.csproj -p:Platform=x64 -c Release
```

### Publish Standalone Portable `.exe`
```powershell
dotnet publish YouTubeDownloader.WinUI3\YouTubeDownloader.WinUI3.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:Platform=x64 `
  -p:PublishReadyToRun=true `
  -p:WindowsPackageType=None `
  -o ".\Release\exe"
```

---

## Python CLI Usage (`download.py`)

If you prefer the terminal interface:
1. Double-click `YouTube_Downloader.bat` or `run.bat` (automatically detects a Python interpreter with working SSL, or falls back to standalone `yt-dlp.exe`).
2. Or run directly:
   ```powershell
   python download.py
   ```

---

## Disclaimer

This tool is created for personal, non-commercial, and educational archival purposes. Please respect content creators and copyright laws, and follow the terms of service of the platforms you download from.
