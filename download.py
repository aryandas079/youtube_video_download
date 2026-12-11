"""
YouTube Downloader — download single videos or playlists as MP3 or MP4.
Features:
- Auto-detects local ffmpeg / ffprobe or system PATH
- Auto-installs / verifies yt-dlp
- High quality audio (320kbps MP3) and video (best MP4)
- Embeds metadata (title, artist, tags)
- Clean progress display and error handling
- Single-click runnable via run.bat or python download.py
"""

import os
import re
import shutil
import subprocess
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
DOWNLOADS_DIR = os.path.join(SCRIPT_DIR, "downloads")
os.makedirs(DOWNLOADS_DIR, exist_ok=True)

# Auto-detect local or system ffmpeg
def get_ffmpeg_dir() -> str | None:
    if os.path.isfile(os.path.join(SCRIPT_DIR, "ffmpeg.exe")):
        return SCRIPT_DIR
    system_ffmpeg = shutil.which("ffmpeg")
    if system_ffmpeg:
        return os.path.dirname(system_ffmpeg)
    return None

FFMPEG_DIR = get_ffmpeg_dir()
if FFMPEG_DIR and FFMPEG_DIR not in os.environ.get("PATH", ""):
    os.environ["PATH"] = FFMPEG_DIR + os.pathsep + os.environ.get("PATH", "")

# Ensure yt-dlp (Python module OR standalone yt-dlp.exe) is available
yt_dlp = None
YT_DLP_EXE: str | None = None


def find_standalone_ytdlp() -> str | None:
    local_app = os.environ.get("LOCALAPPDATA", "")
    candidates = [
        os.path.join(SCRIPT_DIR, "yt-dlp.exe"),
        os.path.join(SCRIPT_DIR, "tools", "yt-dlp.exe"),
        os.path.join(SCRIPT_DIR, "Release", "exe", "tools", "yt-dlp.exe"),
    ]
    if local_app:
        candidates.append(os.path.join(local_app, "MediaDownloader", "tools", "yt-dlp.exe"))
    for path in candidates:
        if os.path.isfile(path):
            return path
    return None


def download_standalone_ytdlp() -> str | None:
    local_app = os.environ.get("LOCALAPPDATA") or SCRIPT_DIR
    tools_dir = os.path.join(local_app, "MediaDownloader", "tools") if os.environ.get("LOCALAPPDATA") else os.path.join(SCRIPT_DIR, "tools")
    os.makedirs(tools_dir, exist_ok=True)
    target = os.path.join(tools_dir, "yt-dlp.exe")
    url = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe"
    try:
        subprocess.check_call(
            ["powershell", "-NoProfile", "-Command", f"Invoke-WebRequest -Uri '{url}' -OutFile '{target}'"],
        )
        if os.path.isfile(target):
            return target
    except Exception:
        pass
    return None


try:
    import yt_dlp  # type: ignore
except ImportError as first_err:
    ssl_ok = True
    try:
        import ssl  # noqa: F401
    except Exception:
        ssl_ok = False

    if ssl_ok:
        print("[*] yt-dlp is not installed. Installing it now...")
        try:
            subprocess.check_call([sys.executable, "-m", "pip", "install", "--upgrade", "yt-dlp"])
            import yt_dlp  # type: ignore
            print("[+] yt-dlp installed successfully!\n")
        except Exception as e:
            print(f"[!] pip install failed ({e}); checking standalone yt-dlp.exe...")

    if yt_dlp is None:
        YT_DLP_EXE = find_standalone_ytdlp()
        if YT_DLP_EXE is None:
            print("[*] Python SSL/yt-dlp unavailable. Downloading standalone yt-dlp.exe...")
            YT_DLP_EXE = download_standalone_ytdlp()
        if YT_DLP_EXE is None:
            print(f"[-] Failed to load yt-dlp: {first_err}")
            print("Please install yt-dlp or place yt-dlp.exe in this folder.")
            input("\nPress Enter to exit...")
            sys.exit(1)
        print(f"[+] Using standalone yt-dlp: {YT_DLP_EXE}\n")

YOUTUBE_URL_RE = re.compile(
    r"^(https?://)?(www\.)?(youtube\.com|youtu\.be|music\.youtube\.com)/",
    re.IGNORECASE,
)


def check_ffmpeg() -> bool:
    """Return True if ffmpeg is available locally or on PATH."""
    return FFMPEG_DIR is not None or shutil.which("ffmpeg") is not None


def is_valid_youtube_url(url: str) -> bool:
    return bool(YOUTUBE_URL_RE.match(url.strip()))


def build_opts(media_type: str, is_playlist: bool) -> dict:
    common = {
        "outtmpl": os.path.join(DOWNLOADS_DIR, "%(title)s.%(ext)s"),
        "noplaylist": not is_playlist,
        "ignoreerrors": is_playlist,
        "windowsfilenames": True,
        "retries": 10,
        "fragment_retries": 10,
    }
    if FFMPEG_DIR:
        common["ffmpeg_location"] = FFMPEG_DIR

    if media_type == "mp3":
        return {
            **common,
            "format": "bestaudio/best",
            "postprocessors": [
                {
                    "key": "FFmpegExtractAudio",
                    "preferredcodec": "mp3",
                    "preferredquality": "320",
                },
                {
                    "key": "FFmpegMetadata",
                    "add_metadata": True,
                },
            ],
        }

    if media_type == "mp4":
        return {
            **common,
            "format": "bestvideo[ext=mp4]+bestaudio[ext=m4a]/bestvideo+bestaudio/best",
            "merge_output_format": "mp4",
            "postprocessors": [
                {
                    "key": "FFmpegMetadata",
                    "add_metadata": True,
                },
            ],
        }

    raise ValueError("Invalid media type selected.")


def download_media(url: str, media_type: str, is_playlist: bool) -> None:
    if media_type not in {"mp3", "mp4"}:
        raise ValueError("Invalid media type selected.")

    ydl_opts = build_opts(media_type, is_playlist)
    kind = "playlist" if is_playlist else "video"
    label = f"{media_type.upper()} {kind}"

    print(f"\n[+] Starting {label} download...")
    print(f"[+] Saving to: {DOWNLOADS_DIR}\n")

    if yt_dlp is not None:
        with yt_dlp.YoutubeDL(ydl_opts) as ydl:
            ydl.download([url])
        return

    assert YT_DLP_EXE is not None
    cmd = [
        YT_DLP_EXE,
        "--windows-filenames",
        "--retries", "10",
        "--fragment-retries", "10",
        "--yes-playlist" if is_playlist else "--no-playlist",
        "-o", os.path.join(DOWNLOADS_DIR, "%(title)s.%(ext)s"),
    ]
    if is_playlist:
        cmd.append("--ignore-errors")
    if FFMPEG_DIR:
        cmd.extend(["--ffmpeg-location", FFMPEG_DIR])

    if media_type == "mp3":
        cmd.extend(["-f", "bestaudio/best", "-x", "--audio-format", "mp3", "--audio-quality", "320K", "--embed-metadata"])
    else:
        cmd.extend(["-f", "bestvideo[ext=mp4]+bestaudio[ext=m4a]/bestvideo+bestaudio/best", "--merge-output-format", "mp4", "--embed-metadata"])

    cmd.append(url)
    subprocess.check_call(cmd)


def prompt_menu() -> str:
    print("=" * 36)
    print("       YouTube Downloader")
    print("=" * 36)
    print("  1. MP3 - Single Video (Audio)")
    print("  2. MP3 - Entire Playlist (Audio)")
    print("  3. MP4 - Single Video (Video)")
    print("  4. MP4 - Entire Playlist (Video)")
    print("  5. Open Downloads Folder")
    print("  6. Exit")
    print("=" * 36)
    return input("\nSelect an option (1-6): ").strip()


def open_downloads_folder():
    try:
        os.startfile(DOWNLOADS_DIR)
        print(f"[+] Opened: {DOWNLOADS_DIR}\n")
    except Exception as e:
        print(f"[-] Could not open folder: {e}\n")


def main() -> None:
    if not check_ffmpeg():
        print(
            "\n[!] Warning: ffmpeg was not found locally or on your PATH.\n"
            "    Audio conversion and video merging may fail.\n"
        )

    choice_map = {
        "1": ("mp3", False),
        "2": ("mp3", True),
        "3": ("mp4", False),
        "4": ("mp4", True),
    }

    while True:
        choice = prompt_menu()

        if choice == "6":
            print("\nGoodbye!")
            break

        if choice == "5":
            open_downloads_folder()
            continue

        if choice not in choice_map:
            print("\n[!] Invalid option. Please choose a number between 1 and 6.\n")
            continue

        url = input("\nPaste YouTube URL: ").strip()
        if not url:
            print("[!] URL cannot be empty.\n")
            continue

        if not is_valid_youtube_url(url):
            print("[!] That doesn't look like a valid YouTube URL.\n")
            continue

        media_type, is_playlist = choice_map[choice]

        try:
            download_media(url, media_type, is_playlist)
            print("\n[v] Download finished successfully!")
            print(f"[v] Saved in: {DOWNLOADS_DIR}\n")
        except yt_dlp.utils.DownloadError as e:
            print(f"\n[-] Download failed: {e}\n")
        except KeyboardInterrupt:
            print("\n[-] Download cancelled by user.\n")
        except Exception as e:
            print(f"\n[-] Unexpected error: {e}\n")


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        print("\nExiting.")
