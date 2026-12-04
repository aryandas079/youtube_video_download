# YouTube & Multi-Site Video/Audio Downloader

> A clean, modern **Windows Desktop App (C# + WinUI 3)** and **Python CLI** powered by `yt-dlp` and `FFmpeg` to download videos, high-res audio, and full playlists from YouTube and **1,750+ supported websites**.

[![Author](https://img.shields.io/badge/Author-Aryan%20Das-4E6B8A?style=for-the-badge)](https://github.com/aryandas079)
[![WinUI 3](https://img.shields.io/badge/UI-C%23%20%2F%20WinUI%203-4E6B8A?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/windows/apps/winui/winui3/)
[![Engine](https://img.shields.io/badge/Engine-yt--dlp-red?style=for-the-badge&logo=youtube)](https://github.com/yt-dlp/yt-dlp)
[![FFmpeg](https://img.shields.io/badge/FFmpeg-Bundled%20%2F%20Local-007808?style=for-the-badge&logo=ffmpeg&logoColor=white)](https://ffmpeg.org/)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-555555?style=for-the-badge)](https://www.microsoft.com/windows)

---

## Author & Socials

**Aryan Das** — *Creator & Developer*

- **LinkedIn**: [@iam-aryandas](https://www.linkedin.com/in/iam-aryandas)
- **GitHub**: [@aryandas079](https://github.com/aryandas079)
- **Instagram**: [@iam_aryandas](https://www.instagram.com/iam_aryandas)

---

## Windows Desktop App (`YouTubeDownloader.WinUI3`)

### Key Features
- **Clean Modern UI**: Built with C# and **WinUI 3** (.NET 10, self-contained / unpackaged) with custom window title bar and segmented navigation tabs.
- **1,750+ Supported Sites (`Other Sites` Dropdown)**: Searchable dropdown bundled from `yt-dlp --list-extractors` (`Assets/supported_sites.txt`) to pick any supported platform (Instagram, TikTok, X, Vimeo, Reddit, SoundCloud, etc.) or use YouTube directly.
- **Format & Quality Customizer**:
  - **Video**: `.mp4`, `.mkv`, `.webm`, `.mov`, `.avi`, `.mp4 (HEVC / H.265)` across **Best**, `4320p (8K)`, `2160p (4K)`, `1440p (2K)`, `1080p`, `720p`, `480p`, `360p`, `240p`, and `144p`.
  - **Audio**: `.mp3`, `.wav`, `.flac`, `.m4a`, `.aac`, `.opus`, `.ogg` with configurable **Bit Depth** (`32-bit`, `24-bit`, `16-bit`, `12-bit`) and **Sample Rate** (`192 kHz` down to `22.05 kHz`).
  - **Playlist**: Download full playlists as Video or Audio using your selected format settings.
- **Live Download Card**: Displays file name, percentage completion, progress bar, downloaded/remaining size, live internet speed, **Pause / Resume** (`--continue`), and **Cancel**.
- **Built-in Library**: Browse all downloaded files in your save directory, **Open** media directly, **Delete** files with confirmation, or **Open Folder** in Explorer.
- **Settings & About**: Configure your custom download directory via the **Settings** gear icon, and view developer info & social links via the **Info (`i`)** button.
- **Zero Python Required**: Automatically uses standalone `yt-dlp.exe` (downloads it on first run into `tools/` if not present) and detects local `ffmpeg.exe`.

---

## Project Structure

```text
youtube_video_download/
├── YouTubeDownloader.WinUI3/          # C# WinUI 3 Windows Desktop App
│   ├── Assets/
│   │   ├── app.ico                    # Application icon (multi-resolution)
│   │   ├── app.png                    # Logo source image
│   │   └── supported_sites.txt        # 1,750+ yt-dlp supported sites
│   ├── Services/
│   │   └── DownloaderService.cs       # yt-dlp + FFmpeg download & progress engine
│   ├── App.xaml / App.xaml.cs         # Application entry point & theme resources
│   ├── MainWindow.xaml / .cs          # Main UI (Downloader, Library, Customizer, Settings, About)
│   ├── app.manifest                   # Windows DPI & OS compatibility manifest
│   └── YouTubeDownloader.WinUI3.csproj
│
├── download.py                        # Python CLI downloader script
├── YouTube_Downloader.bat             # Windows 1-click CLI launcher
├── run.bat                            # Alternative CLI batch launcher
├── .gitignore
└── README.md
```

---

## Build & Publish the Windows App

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (or newer)
- Windows 10 (1809+) or Windows 11 (`x64`)
- `ffmpeg.exe` placed in the root folder or published app directory (for video/audio merging & format conversion)

### Build & Run
```powershell
dotnet build YouTubeDownloader.WinUI3\YouTubeDownloader.WinUI3.csproj -p:Platform=x64 -c Release
dotnet run --project YouTubeDownloader.WinUI3\YouTubeDownloader.WinUI3.csproj -p:Platform=x64 -c Release
```

### Publish Standalone Windows App
Creates a self-contained executable with ReadyToRun precompilation so anyone can run it directly without installing .NET or Python:

```powershell
dotnet publish YouTubeDownloader.WinUI3\YouTubeDownloader.WinUI3.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:Platform=x64 `
  -p:PublishReadyToRun=true `
  -o ".\YouTubeDownloaderApp"
```

*(Optional)* Copy `ffmpeg.exe` into `.\YouTubeDownloaderApp\` so the folder is 100% portable.

---

## Python CLI Usage (`download.py`)

If you prefer the terminal interface:
1. Ensure **Python 3.8+** is installed and added to `PATH`.
2. Place `ffmpeg.exe`, `ffplay.exe`, and `ffprobe.exe` in the repository root (download from [gyan.dev](https://www.gyan.dev/ffmpeg/builds/) or [BtbN FFmpeg-Builds](https://github.com/BtbN/FFmpeg-Builds/releases)).
3. Double-click `YouTube_Downloader.bat` (or `run.bat`), or run:
   ```powershell
   python download.py
   ```

---

## Troubleshooting

- **Missing `ffmpeg.exe`**: Place `ffmpeg.exe` in the project root (or alongside `YouTubeDownloader.WinUI3.exe`). Without FFmpeg, high-resolution video/audio merging and audio transcoding (`wav`, `flac`, `mp3`, etc.) cannot run.
- **HTTP 403 or extractor failure**: Update `yt-dlp.exe` inside `tools/` (or run `yt-dlp.exe -U` / `python -m pip install --upgrade yt-dlp`) to get the latest site extractors.

---

## Disclaimer

This tool is created for personal, non-commercial, and educational archival purposes. Please respect content creators and copyright laws, and follow the terms of service of the platforms you download from.
