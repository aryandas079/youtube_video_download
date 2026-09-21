# YouTube Video & Audio Downloader

> A fast, lightweight, and hassle-free tool to download single YouTube videos or entire playlists as high-definition **MP4 videos** or crystal-clear **320kbps MP3 audio** with embedded metadata.

[![Author](https://img.shields.io/badge/Author-Aryan%20Das-blue.svg?style=for-the-badge)](https://github.com/)
[![Python](https://img.shields.io/badge/Python-3.8+-3776AB.svg?style=for-the-badge&logo=python&logoColor=white)](https://www.python.org/)
[![Engine](https://img.shields.io/badge/Engine-yt--dlp-red.svg?style=for-the-badge&logo=youtube)](https://github.com/yt-dlp/yt-dlp)
[![FFmpeg](https://img.shields.io/badge/FFmpeg-Included-007808.svg?style=for-the-badge&logo=ffmpeg&logoColor=white)](https://ffmpeg.org/)
[![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20macOS%20%7C%20Linux-555555.svg?style=for-the-badge)]()

---

##  Author

**Aryan Das**  
*Creator & Developer*

---

## Key Features

-  **Highest Quality MP4 Video**: Automatically detects and merges the best available video and audio streams into an `.mp4` container.
-  **Studio Quality MP3 (320 kbps)**: Extracts and converts audio tracks to pristine 320 kbps MP3 files.
-  **Playlist & Single Video Support**: Seamlessly download individual clips or complete playlists with a single URL.
-  **Automatic Metadata Tagging**: Embeds titles, artists, track numbers, and metadata directly into media files.
-  **Bundled FFmpeg (Windows)**: Pre-configured local `ffmpeg.exe`, `ffplay.exe`, and `ffprobe.exe` binaries — no manual PATH setup needed.
-  **1-Click Launchers**: Double-click [`YouTube_Downloader.bat`](file:///c:/Users/aryan/Downloads/Youtube%20Downloads/youtube_video_download/YouTube_Downloader.bat) or [`run.bat`](file:///c:/Users/aryan/Downloads/Youtube%20Downloads/youtube_video_download/run.bat) to start immediately.
-  **Self-Managing Dependencies**: Automatically checks and installs the latest version of `yt-dlp` upon first run.
-  **Quick-Access Folder Launcher**: Built-in menu shortcut to instantly open your downloads folder in Windows Explorer.

---

##  Project Structure

```text
youtube_video_download/
│
├── downloads/                  # Output directory where all downloaded media is stored
├── download.py                 # Core Python application logic
├── YouTube_Downloader.bat      # Windows 1-click launcher
├── run.bat                     # Alternative batch launcher
├── ffmpeg.exe                  # Bundled FFmpeg multimedia encoder
├── ffplay.exe                  # Bundled FFplay media player
├── ffprobe.exe                 # Bundled FFprobe stream analyzer
├── README.md                   # Project documentation
└── .venv/                      # Optional Python virtual environment
```

---

##  Prerequisites

Before running the application, make sure you have:

1. **Python 3.8 or newer** installed on your system.  
   - Download from [python.org](https://www.python.org/downloads/).  
   - **Important:** Ensure you check **"Add Python to PATH"** during installation.
2. **Internet Connection** to fetch videos from YouTube.
3. *(Optional)* Git if you are cloning the repository.

---

##  Quick Start

### Method 1: The Easy Way (Windows One-Click)
Simply double-click either:
- **`YouTube_Downloader.bat`** or
- **`run.bat`**

The script will automatically detect your Python environment, verify required packages, and open the interactive terminal menu.

---

### Method 2: Command Line

1. Open your terminal / PowerShell in the project directory:
   ```powershell
   cd "c:\Users\username\Downloads\Youtube Downloads\youtube_video_download"
   ```

2. *(Recommended)* Activate your virtual environment if using one:
   ```powershell
   .venv\Scripts\activate
   ```

3. Run the script:
   ```powershell
   python download.py
   ```

---

##  Detailed Process: How to Download a Video

Follow this step-by-step tutorial to download any video or playlist:

### Step 1: Copy the YouTube Link
1. Go to [YouTube](https://www.youtube.com) or [YouTube Music](https://music.youtube.com).
2. Open the video or playlist you want to download.
3. Copy the URL from your browser's address bar or click **Share** > **Copy Link**.
   - *Example single video URL:* `https://www.youtube.com/watch?v=dQw4w9WgXcQ`
   - *Example short URL:* `https://youtu.be/dQw4w9WgXcQ`
   - *Example playlist URL:* `https://www.youtube.com/playlist?list=PLrEnWoR732-DN_v8_3fG25ZfLpQ7_6V9b`

---

### Step 2: Open the Downloader
Double-click [`YouTube_Downloader.bat`](file:///c:/Users/aryan/Downloads/Youtube%20Downloads/youtube_video_download/YouTube_Downloader.bat) (or run `python download.py`).

You will see the main menu:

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
Type the number corresponding to what you wish to download and press <kbd>Enter</kbd>:

| Option | What it does | Best For |
|:---:|:---|:---|
| **`1`** | **MP3 - Single Video** | Songs, podcasts, lectures, or interviews where you only need 320kbps audio. |
| **`2`** | **MP3 - Entire Playlist** | Downloading complete music albums or audio series in batch. |
| **`3`** | **MP4 - Single Video** | High-definition video with full audio merged into a single `.mp4` file. |
| **`4`** | **MP4 - Entire Playlist** | Full video series, tutorials, course modules, or collections. |
| **`5`** | **Open Downloads Folder** | Quickly launches the `downloads` directory in Windows Explorer. |
| **`6`** | **Exit** | Closes the program. |

---

### Step 4: Paste the URL & Start Download
1. When prompted with `Paste YouTube URL: `, right-click in the terminal or press <kbd>Ctrl</kbd> + <kbd>V</kbd> to paste your link.
2. Press <kbd>Enter</kbd>.
3. The downloader will:
   - Validate the URL.
   - Fetch video information.
   - Display a live progress bar showing download speed, ETA, and file size.
   - Automatically process audio conversion or video merging via FFmpeg.
   - Tag the file with title, artist, and track metadata.

---

### Step 5: Access Your Files
Once the terminal displays `[v] Download finished successfully!`, your file is ready!

- All files are saved into the [`downloads/`](file:///c:/Users/aryan/Downloads/Youtube%20Downloads/youtube_video_download/downloads) folder inside the project directory.
- You can quickly open this folder at any time by selecting **Option 5** from the menu.

---

##  Troubleshooting & FAQ

### Q1: `[ERROR] Python was not found on your system!`
- **Solution**: Install Python from [python.org](https://www.python.org/). During installation, make sure to check the box that says **"Add Python to PATH"**.

### Q2: Download fails or throws an HTTP 403 / Signature extraction error
- YouTube frequently updates its security algorithms. Update `yt-dlp` to the latest release by running:
  ```powershell
  python -m pip install --upgrade yt-dlp
  ```

### Q3: Where is FFmpeg located?
- The project comes pre-packaged with `ffmpeg.exe`, `ffprobe.exe`, and `ffplay.exe` in the root folder. The Python script automatically detects these binaries, so you don't have to configure any system PATH variables.

### Q4: How do I cancel a download in progress?
- Press <kbd>Ctrl</kbd> + <kbd>C</kbd> in the console window. The script will cleanly cancel the active job and return you safely.

---

##  Disclaimer

This tool is designed and intended strictly for personal, non-commercial, and educational archival purposes. Please respect content creators and copyright laws in your jurisdiction. Downloading copyrighted content without authorization may violate [YouTube's Terms of Service](https://www.youtube.com/t/terms).

---

##  License

Created with ❤️ by **[Aryan Das](https://github.com/aryandas079)**.  
Feel free to use, modify, and share for personal projects!
