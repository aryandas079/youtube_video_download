# YouTube Video & Audio Downloader

> A fast, lightweight, and hassle-free tool to download single YouTube videos or entire playlists as high-definition **MP4 videos** or crystal-clear **320kbps MP3 audio** with embedded metadata.

[![Author](https://img.shields.io/badge/Author-Aryan%20Das-blue.svg?style=for-the-badge)](https://github.com/aryandas079)
[![Python](https://img.shields.io/badge/Python-3.8+-3776AB.svg?style=for-the-badge&logo=python&logoColor=white)](https://www.python.org/)
[![Engine](https://img.shields.io/badge/Engine-yt--dlp-red.svg?style=for-the-badge&logo=youtube)](https://github.com/yt-dlp/yt-dlp)
[![FFmpeg](https://img.shields.io/badge/FFmpeg-Required%20(Local%20or%20PATH)-007808.svg?style=for-the-badge&logo=ffmpeg&logoColor=white)](https://ffmpeg.org/)
[![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20macOS%20%7C%20Linux-555555.svg?style=for-the-badge)]()

---

## Author

**Aryan Das**  
*Creator & Developer*

---

## Key Features

- **Highest Quality MP4 Video**: Automatically detects and merges separate high-resolution video and audio streams into a single, seamless `.mp4` file.
- **Studio Quality MP3 (320 kbps)**: Converts audio tracks directly to crisp 320 kbps MP3 files.
- **Playlist & Single Video Support**: Download individual tracks or complete playlists with a single URL.
- **Automatic Metadata Tagging**: Embeds title, artist, album, and track metadata directly into your files.
- **Zero-Configuration Portable FFmpeg**: Simply drop `ffmpeg.exe`, `ffprobe.exe`, and `ffplay.exe` directly into the project root folder — no manual Windows PATH editing needed!
- **1-Click Launchers**: Run immediately by double-clicking [`YouTube_Downloader.bat`](file:///c:/Users/aryan/Downloads/Youtube%20Downloads/youtube_video_download/YouTube_Downloader.bat) or [`run.bat`](file:///c:/Users/aryan/Downloads/Youtube%20Downloads/youtube_video_download/run.bat).
- **Self-Managing Dependencies**: Automatically checks and installs/updates `yt-dlp` upon launch.
- **Instant Folder Shortcut**: Built-in menu option to open your `downloads` folder in Windows File Explorer.

---

## Project Structure & File Placement

To ensure the downloader works with full capabilities (video merging & MP3 audio conversion), place the files in the directory as shown below:

```text
youtube_video_download/
│
├── downloads/                  # Output folder (auto-created; all downloaded files go here)
├── download.py                 # Main Python application script
├── YouTube_Downloader.bat      # Windows 1-click launcher
├── run.bat                     # Alternative batch launcher
│
│   ┌── [REQUIRED FOR CONVERSION & MERGING] ──────────────────────────┐
├── ├── ffmpeg.exe              # Download & keep in this root folder │
├── ├── ffplay.exe              # Download & keep in this root folder │
├── └── ffprobe.exe             # Download & keep in this root folder │
│   └─────────────────────────────────────────────────────────────────┘
│
├── README.md                   # Documentation & guide
└── .venv/                      # Optional Python virtual environment
```

> [!IMPORTANT]  
> Notice that **`ffmpeg.exe`**, **`ffplay.exe`**, and **`ffprobe.exe`** must be placed **directly in the root folder** alongside `download.py`. When kept here, the program detects them automatically without needing any system environment variables or PATH configuration.

---

## FFmpeg Setup Guide (Required)

YouTube stores high-resolution video (1080p, 1440p, 4K) and audio in separate streams. **FFmpeg is required** to merge them into a single playable MP4 file and to encode audio into 320 kbps MP3.

Follow these 3 easy steps to set up FFmpeg:

### 1. Download FFmpeg
Download a Windows build from one of the official distribution sources:
- **[gyan.dev FFmpeg Builds](https://www.gyan.dev/ffmpeg/builds/)** *(Recommended: Download `ffmpeg-release-essentials.zip`)*
- **[BtbN Releases on GitHub](https://github.com/BtbN/FFmpeg-Builds/releases)** *(Download `ffmpeg-master-latest-win64-gpl.zip`)*

### 2. Extract the Executable Files
1. Open the downloaded `.zip` archive.
2. Navigate inside the extracted folder into the **`bin`** folder.
3. Locate the three executable files:
   - `ffmpeg.exe`
   - `ffplay.exe`
   - `ffprobe.exe`

### 3. Place Them in the Project Directory
Copy all three files (`ffmpeg.exe`, `ffplay.exe`, and `ffprobe.exe`) and paste them **directly into the root of this project folder**:

```
c:\Users\aryan\Downloads\Youtube Downloads\youtube_video_download\
```

*(They must be in the same folder as `download.py` and `YouTube_Downloader.bat`)*.

> [!TIP]
> Once these 3 files are in your project folder, the script will automatically detect them and enable high-definition video merging and 320 kbps MP3 extraction immediately!

---

## Prerequisites

1. **Python 3.8 or newer**:
   - Download from [python.org](https://www.python.org/downloads/).
   - **Crucial:** Check the box that says **"Add Python to PATH"** during setup.
2. **FFmpeg Binaries**:
   - `ffmpeg.exe`, `ffplay.exe`, and `ffprobe.exe` placed in the project folder (see [FFmpeg Setup Guide](#ffmpeg-setup-guide-required) above).
3. **Internet Connection** to fetch videos from YouTube.

---

## Quick Start

### Method 1: The Easy Way (Windows One-Click)
Simply double-click either:
- **`YouTube_Downloader.bat`** or
- **`run.bat`**

The batch launcher will automatically detect Python, install or update `yt-dlp` if missing, and launch the downloader menu.

---

### Method 2: Command Line

1. Open your terminal or PowerShell in this folder:
   ```powershell
   cd "c:\Users\username\Downloads\Youtube Downloads\youtube_video_download"
   ```

2. *(Optional)* Activate your virtual environment:
   ```powershell
   .venv\Scripts\activate
   ```

3. Run the script:
   ```powershell
   python download.py
   ```

---

## Detailed Process: How to Download a Video

Follow this step-by-step tutorial to download any video or playlist:

### Step 1: Copy the YouTube Link
1. Open [YouTube](https://www.youtube.com) or [YouTube Music](https://music.youtube.com).
2. Go to the video or playlist you wish to download.
3. Copy the URL from your browser's address bar or click **Share** > **Copy Link**.
   - *Single Video URL:* `https://www.youtube.com/watch?v=dQw4w9WgXcQ`
   - *Shortened Link:* `https://youtu.be/dQw4w9WgXcQ`
   - *Playlist URL:* `https://www.youtube.com/playlist?list=PLrEnWoR732-DN_v8_3fG25ZfLpQ7_6V9b`

---

### Step 2: Launch the Downloader
Double-click [`YouTube_Downloader.bat`](file:///c:/Users/aryan/Downloads/Youtube%20Downloads/youtube_video_download/YouTube_Downloader.bat) (or run `python download.py`).

You will be greeted with the main menu:

```text
====================================
       YouTube Downloader
====================================
  1. MP3 - Single Video (Audio)
  2. MP3 - Entire Playlist (Audio)
  3. MP4 - Single Video (Video)
  4. MP4 - Entire Playlist (Video)
  5. Open Downloads Folder
  6. Exit
====================================

Select an option (1-6):
```

---

### Step 3: Choose Your Desired Format
Enter a number from **1 to 6** and press <kbd>Enter</kbd>:

| Option | What it does | Recommended For |
|:---:|:---|:---|
| **`1`** | **MP3 - Single Video** | Songs, podcasts, lectures, or interviews where you only need 320kbps audio. |
| **`2`** | **MP3 - Entire Playlist** | Downloading full music albums or discographies in batch. |
| **`3`** | **MP4 - Single Video** | Best-quality video and audio merged into a standard `.mp4` file. |
| **`4`** | **MP4 - Entire Playlist** | Complete series, tutorials, course playlists, or collections. |
| **`5`** | **Open Downloads Folder** | Quickly pops open the `downloads` directory in Windows File Explorer. |
| **`6`** | **Exit** | Exits the application cleanly. |

---

### Step 4: Paste the URL & Start Download
1. When prompted with `Paste YouTube URL: `, paste your copied link (<kbd>Ctrl</kbd> + <kbd>V</kbd> or right-click).
2. Press <kbd>Enter</kbd>.
3. The downloader will:
   - Verify the link.
   - Fetch video information.
   - Stream the download with a live progress bar (speed, ETA, size).
   - Use your local FFmpeg to convert/merge files seamlessly.
   - Embed title, artist, and track metadata into the output file.

---

### Step 5: Locate Your Downloaded Media
When the download finishes, the console will display:
```text
[v] Download finished successfully!
[v] Saved in: ...\youtube_video_download\downloads
```

- All downloads are safely organized inside the [`downloads/`](file:///c:/Users/aryan/Downloads/Youtube%20Downloads/youtube_video_download/downloads) directory.
- You can instantly open this folder anytime by choosing **Option 5** in the main menu.

---

## Troubleshooting & FAQ

### Q1: `[!] Warning: ffmpeg was not found locally or on your PATH.`
- **Cause**: The script cannot find `ffmpeg.exe`.
- **Solution**: Download FFmpeg and place **`ffmpeg.exe`**, **`ffplay.exe`**, and **`ffprobe.exe`** directly into the project directory alongside `download.py`. Refer to the [FFmpeg Setup Guide](#ffmpeg-setup-guide-required).

### Q2: `[ERROR] Python was not found on your system!`
- **Solution**: Install Python from [python.org](https://www.python.org/). When the installer opens, make sure to check the box for **"Add Python to PATH"**.

### Q3: Download fails with HTTP 403 or signature extraction error
- YouTube frequently updates its web players. Update `yt-dlp` to the latest release with:
  ```powershell
  python -m pip install --upgrade yt-dlp
  ```

### Q4: How do I cancel a download while in progress?
- Press <kbd>Ctrl</kbd> + <kbd>C</kbd> in the console. The script handles the interrupt gracefully and returns safely.

---

## Disclaimer

This tool is created strictly for personal, non-commercial, and educational archival purposes. Please respect content creators and copyright laws. Downloading copyrighted content without authorization may violate [YouTube's Terms of Service](https://www.youtube.com/t/terms).

---

## License

Created by **[Aryan Das](https://github.com/aryandas079)**.  
Feel free to use, modify, and share for personal projects!
