using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Text.RegularExpressions;

namespace YouTubeDownloader.WinUI3.Services;

public enum DownloadMode
{
    Video,
    Audio,
    Playlist
}

public sealed record DownloadOptions(
    DownloadMode Mode = DownloadMode.Video,
    string VideoFormat = "mp4",
    string VideoQuality = "best",
    string AudioFormat = "mp3",
    string AudioBitDepth = "24",
    string AudioSampleRateKhz = "48",
    bool PlaylistAsAudio = false);

public sealed record DownloadProgressInfo(
    string FileName,
    double Percentage,
    string SizeStatus,
    string SpeedText,
    bool IsIndeterminate = false,
    bool IsCompleted = false);

public sealed class FormatNotAvailableException : Exception
{
    public FormatNotAvailableException(string message) : base(message) { }
}

public sealed class DownloaderService
{
    private const string YtDlpReleaseUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";
    private const string FfmpegZipUrl = "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl.zip";

    private static readonly Regex ProgressRegex = new(
        @"\[download\]\s+(\d+(?:\.\d+)?)%\s+of\s+~?\s*([^\s]+)(?:\s+at\s+([^\s]+))?(?:\s+ETA\s+([^\s]+))?",
        RegexOptions.Compiled);

    private static readonly Regex DestinationRegex = new(
        @"\[download\]\s+Destination:\s+(.+)$",
        RegexOptions.Compiled);

    private static readonly Regex MergerRegex = new(
        @"\[Merger\]\s+Merging formats into\s+""(.+)""",
        RegexOptions.Compiled);

    private static readonly Regex AlreadyDownloadedRegex = new(
        @"\[download\]\s+(.+)\s+has already been downloaded",
        RegexOptions.Compiled);

    private static readonly HttpClient HttpClient = new();

    public static string WritableToolsDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MediaDownloader",
        "tools");

    public string? FindExecutable(string exeName, bool searchPath = true)
    {
        var baseDir = AppContext.BaseDirectory;
        var candidates = new List<string>
        {
            // Prefer user-writable updated tools first (so auto/manual yt-dlp updates take effect even in MSIX)
            Path.Combine(WritableToolsDir, exeName),
            Path.Combine(baseDir, exeName),
            Path.Combine(baseDir, "tools", exeName)
        };

        var dir = new DirectoryInfo(baseDir);
        for (int i = 0; i < 6 && dir?.Parent != null; i++)
        {
            dir = dir.Parent;
            candidates.Add(Path.Combine(dir.FullName, exeName));
            candidates.Add(Path.Combine(dir.FullName, "tools", exeName));
        }

        foreach (var path in candidates)
        {
            if (File.Exists(path))
                return path;
        }

        if (!searchPath)
            return null;

        var pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrEmpty(pathEnv))
        {
            foreach (var p in pathEnv.Split(Path.PathSeparator))
            {
                if (string.IsNullOrWhiteSpace(p)) continue;
                var full = Path.Combine(p.Trim(), exeName);
                if (File.Exists(full))
                    return full;
            }
        }

        return null;
    }

    public async Task<string> EnsureYtDlpAsync(IProgress<DownloadProgressInfo>? progress, CancellationToken ct)
    {
        var existing = FindExecutable("yt-dlp.exe", searchPath: false);
        if (existing != null)
            return existing;

        progress?.Report(new DownloadProgressInfo("Downloading yt-dlp.exe (first-time setup)...", 0, "0 MB", "--", IsIndeterminate: true));
        return await DownloadLatestYtDlpAsync(ct);
    }

    public async Task<string> EnsureFfmpegAsync(IProgress<DownloadProgressInfo>? progress, CancellationToken ct)
    {
        var writableFfmpeg = Path.Combine(WritableToolsDir, "ffmpeg.exe");
        var writableFfprobe = Path.Combine(WritableToolsDir, "ffprobe.exe");

        if (File.Exists(writableFfmpeg) && File.Exists(writableFfprobe))
            return writableFfmpeg;

        // If bundled inside the app (e.g. WindowsApps MSIX folder) or on disk, copy into WritableToolsDir
        // so child processes like yt-dlp.exe always have full ACL access without WindowsApps restrictions.
        var foundFfmpeg = FindExecutable("ffmpeg.exe");
        var foundFfprobe = FindExecutable("ffprobe.exe");
        if (foundFfmpeg != null && foundFfprobe != null)
        {
            Directory.CreateDirectory(WritableToolsDir);
            if (!File.Exists(writableFfmpeg))
            {
                progress?.Report(new DownloadProgressInfo("Preparing FFmpeg...", 0, "Copying...", "--", IsIndeterminate: true));
                File.Copy(foundFfmpeg, writableFfmpeg, overwrite: true);
            }
            if (!File.Exists(writableFfprobe))
            {
                File.Copy(foundFfprobe, writableFfprobe, overwrite: true);
            }
            return writableFfmpeg;
        }

        return await DownloadLatestFfmpegAsync(progress, ct);
    }

    public async Task<string> DownloadLatestFfmpegAsync(IProgress<DownloadProgressInfo>? progress = null, CancellationToken ct = default)
    {
        Directory.CreateDirectory(WritableToolsDir);
        var targetFfmpeg = Path.Combine(WritableToolsDir, "ffmpeg.exe");
        var zipPath = Path.Combine(WritableToolsDir, "ffmpeg.zip");

        progress?.Report(new DownloadProgressInfo("Downloading FFmpeg...", 0, "Fetching...", "--", IsIndeterminate: true));

        using (var response = await HttpClient.GetAsync(FfmpegZipUrl, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            response.EnsureSuccessStatusCode();
            await using var fs = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None);
            await response.Content.CopyToAsync(fs, ct);
        }

        progress?.Report(new DownloadProgressInfo("Extracting FFmpeg...", 0, "Extracting...", "--", IsIndeterminate: true));

        using (var archive = ZipFile.OpenRead(zipPath))
        {
            foreach (var entry in archive.Entries)
            {
                if (entry.Name.Equals("ffmpeg.exe", StringComparison.OrdinalIgnoreCase) ||
                    entry.Name.Equals("ffprobe.exe", StringComparison.OrdinalIgnoreCase))
                {
                    var dest = Path.Combine(WritableToolsDir, entry.Name);
                    entry.ExtractToFile(dest, overwrite: true);
                }
            }
        }

        try { File.Delete(zipPath); } catch { /* ignore */ }

        if (!File.Exists(targetFfmpeg))
            throw new FileNotFoundException("Failed to extract ffmpeg.exe.");

        return targetFfmpeg;
    }

    public async Task<string> DownloadLatestYtDlpAsync(CancellationToken ct = default)
    {
        Directory.CreateDirectory(WritableToolsDir);
        var targetPath = Path.Combine(WritableToolsDir, "yt-dlp.exe");
        var tempPath = targetPath + ".tmp";

        using var response = await HttpClient.GetAsync(YtDlpReleaseUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        await using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await response.Content.CopyToAsync(fs, ct);
        }

        File.Move(tempPath, targetPath, overwrite: true);
        return targetPath;
    }

    public async Task<string> GetYtDlpVersionAsync(CancellationToken ct = default)
    {
        var exe = FindExecutable("yt-dlp.exe", searchPath: false);
        if (exe == null)
            return "Not installed";

        var psi = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = "--version",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi);
        if (process == null) return "Unknown";
        var output = (await process.StandardOutput.ReadToEndAsync(ct)).Trim();
        await process.WaitForExitAsync(ct);
        return string.IsNullOrWhiteSpace(output) ? "Unknown" : output;
    }

    public async Task<bool> AutoUpdateIfDueAsync(CancellationToken ct = default)
    {
        try
        {
            var stampFile = Path.Combine(WritableToolsDir, "last_update_check.txt");
            if (File.Exists(stampFile))
            {
                var text = await File.ReadAllTextAsync(stampFile, ct);
                if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var lastCheck) &&
                    DateTime.UtcNow - lastCheck < TimeSpan.FromHours(24))
                {
                    return false;
                }
            }

            Directory.CreateDirectory(WritableToolsDir);
            await DownloadLatestYtDlpAsync(ct);
            await File.WriteAllTextAsync(stampFile, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), ct);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task DownloadAsync(
        string url,
        string outputFolder,
        DownloadOptions options,
        IProgress<DownloadProgressInfo> progress,
        Action<string>? onLogLine,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("Please enter a valid video or playlist URL.", nameof(url));

        Directory.CreateDirectory(outputFolder);

        var ytDlpPath = await EnsureYtDlpAsync(progress, ct);
        var ffmpegPath = await EnsureFfmpegAsync(progress, ct);

        var args = BuildArguments(url.Trim(), outputFolder, options, ffmpegPath);
        onLogLine?.Invoke($"> \"{ytDlpPath}\" {args}");

        var psi = new ProcessStartInfo
        {
            FileName = ytDlpPath,
            Arguments = args,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        process.Start();

        using var reg = ct.Register(() =>
        {
            try
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
            catch { /* ignore */ }
        });

        string currentFileName = "Fetching media info...";
        string lastSize = "--";
        string lastSpeed = "--";
        double lastPct = 0;

        progress.Report(new DownloadProgressInfo(currentFileName, 0, lastSize, lastSpeed, IsIndeterminate: true));

        var stdoutTask = ReadStreamAsync(process.StandardOutput, line =>
        {
            onLogLine?.Invoke(line);

            var destMatch = DestinationRegex.Match(line);
            if (destMatch.Success)
            {
                currentFileName = Path.GetFileName(destMatch.Groups[1].Value.Trim());
                progress.Report(new DownloadProgressInfo(currentFileName, lastPct, lastSize, lastSpeed, IsIndeterminate: lastPct <= 0));
                return;
            }

            var mergerMatch = MergerRegex.Match(line);
            if (mergerMatch.Success)
            {
                currentFileName = Path.GetFileName(mergerMatch.Groups[1].Value.Trim());
                progress.Report(new DownloadProgressInfo(currentFileName, 99, lastSize, "Merging...", IsIndeterminate: true));
                return;
            }

            var alreadyMatch = AlreadyDownloadedRegex.Match(line);
            if (alreadyMatch.Success)
            {
                currentFileName = Path.GetFileName(alreadyMatch.Groups[1].Value.Trim());
                lastPct = 100;
                progress.Report(new DownloadProgressInfo(currentFileName, 100, "Already downloaded", "0 B/s", IsCompleted: true));
                return;
            }

            var match = ProgressRegex.Match(line);
            if (match.Success && double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var pct))
            {
                lastPct = pct;
                var totalSize = match.Groups[2].Value;
                var speed = match.Groups[3].Success ? match.Groups[3].Value : "--";
                var eta = match.Groups[4].Success ? match.Groups[4].Value : "";

                lastSize = FormatSizeProgress(pct, totalSize, eta);
                lastSpeed = speed;

                progress.Report(new DownloadProgressInfo(currentFileName, pct, lastSize, lastSpeed));
            }
        }, ct);

        var stderrErrors = new List<string>();
        var stderrTask = ReadStreamAsync(process.StandardError, line =>
        {
            stderrErrors.Add(line);
            onLogLine?.Invoke($"[stderr] {line}");
        }, ct);

        await Task.WhenAll(stdoutTask, stderrTask, process.WaitForExitAsync(ct));

        if (ct.IsCancellationRequested)
            throw new OperationCanceledException(ct);

        if (process.ExitCode != 0)
        {
            var combinedErrors = string.Join("\n", stderrErrors);
            if (combinedErrors.Contains("Requested format is not available", StringComparison.OrdinalIgnoreCase) ||
                combinedErrors.Contains("format is not available", StringComparison.OrdinalIgnoreCase) ||
                combinedErrors.Contains("No video formats found", StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatNotAvailableException("Selected setting is not available.");
            }

            var errorLines = stderrErrors
                .Where(l => l.Contains("ERROR:", StringComparison.OrdinalIgnoreCase))
                .ToList();
            var errMsg = errorLines.Count > 0
                ? string.Join(Environment.NewLine, errorLines)
                : (stderrErrors.LastOrDefault() ?? $"yt-dlp exited with code {process.ExitCode}.");

            throw new InvalidOperationException(errMsg);
        }

        progress.Report(new DownloadProgressInfo(currentFileName, 100, "Completed", "Done", IsCompleted: true));
    }

    private static string BuildArguments(string url, string outputFolder, DownloadOptions options, string? ffmpegPath)
    {
        bool isPlaylist = options.Mode == DownloadMode.Playlist;
        bool isAudio = options.Mode == DownloadMode.Audio || (isPlaylist && options.PlaylistAsAudio);

        var outTemplate = Path.Combine(outputFolder, isPlaylist ? "%(playlist_index)02d - %(title)s.%(ext)s" : "%(title)s.%(ext)s");
        var parts = new List<string>
        {
            "--newline",
            "--no-warnings",
            "--force-ipv4",
            "--concurrent-fragments 8",
            "--socket-timeout 15",
            "--continue",
            "--windows-filenames",
            "--retries 5",
            "--fragment-retries 5",
            isPlaylist ? "--yes-playlist --ignore-errors" : "--no-playlist",
            $"--output \"{outTemplate}\""
        };

        if (!string.IsNullOrEmpty(ffmpegPath))
        {
            var ffmpegDir = Path.GetDirectoryName(ffmpegPath)!;
            parts.Add($"--ffmpeg-location \"{ffmpegDir}\"");
        }

        if (isAudio)
        {
            parts.Add("-f \"bestaudio/best\"");
            var audioFmt = options.AudioFormat.ToLowerInvariant();
            parts.Add($"-x --audio-format {audioFmt} --audio-quality 0 --embed-metadata");

            var sampleRateHz = ParseSampleRateHz(options.AudioSampleRateKhz);
            var ffArgs = new List<string> { $"-ar {sampleRateHz}" };

            if (audioFmt == "wav")
            {
                var pcmCodec = options.AudioBitDepth switch
                {
                    "24" => "pcm_s24le",
                    "32" => "pcm_s32le",
                    "12" => "pcm_s16le",
                    _ => "pcm_s16le"
                };
                ffArgs.Add($"-c:a {pcmCodec}");
                if (options.AudioBitDepth == "12")
                    ffArgs.Add("-bits_per_raw_sample 12");
            }
            else if (audioFmt == "flac")
            {
                var sampleFmt = options.AudioBitDepth switch
                {
                    "24" or "32" => "s32",
                    _ => "s16"
                };
                ffArgs.Add($"-sample_fmt {sampleFmt}");
            }

            parts.Add($"--postprocessor-args \"ExtractAudio:{string.Join(" ", ffArgs)}\"");
        }
        else
        {
            var heightFilter = options.VideoQuality.Equals("best", StringComparison.OrdinalIgnoreCase)
                ? ""
                : $"[height<={options.VideoQuality.TrimEnd('p', 'P')}]";

            var fmt = options.VideoFormat.ToLowerInvariant();
            if (fmt == "hevc")
            {
                parts.Add($"-f \"bestvideo{heightFilter}+bestaudio/best{heightFilter}\"");
                parts.Add("--merge-output-format mp4 --embed-metadata");
                parts.Add("--postprocessor-args \"Merger:-c:v libx265 -c:a aac\"");
            }
            else
            {
                parts.Add($"-f \"bestvideo{heightFilter}[ext={fmt}]+bestaudio/bestvideo{heightFilter}+bestaudio/best{heightFilter}\"");
                parts.Add($"--merge-output-format {fmt} --embed-metadata");
            }
        }

        parts.Add($"\"{url}\"");
        return string.Join(" ", parts);
    }

    private static int ParseSampleRateHz(string khz)
    {
        if (double.TryParse(khz, NumberStyles.Float, CultureInfo.InvariantCulture, out var val))
            return (int)Math.Round(val * 1000);
        return 48000;
    }

    private static string FormatSizeProgress(double pct, string totalSizeStr, string eta)
    {
        var remaining = string.IsNullOrEmpty(eta) ? "" : $" • {eta} left";
        if (TryParseSize(totalSizeStr, out var totalBytes))
        {
            var downloadedBytes = totalBytes * (pct / 100.0);
            var remainingBytes = Math.Max(0, totalBytes - downloadedBytes);
            return $"{FormatBytes(downloadedBytes)} / {FormatBytes(totalBytes)} ({FormatBytes(remainingBytes)} left)";
        }
        return $"{pct:F0}% of {totalSizeStr}{remaining}";
    }

    private static bool TryParseSize(string text, out double bytes)
    {
        bytes = 0;
        var m = Regex.Match(text.Trim(), @"^(\d+(?:\.\d+)?)\s*([KMG]?i?B)$", RegexOptions.IgnoreCase);
        if (!m.Success) return false;
        if (!double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var val))
            return false;

        var unit = m.Groups[2].Value.ToUpperInvariant();
        double mult = unit switch
        {
            "B" => 1,
            "KB" => 1_000,
            "KIB" => 1_024,
            "MB" => 1_000_000,
            "MIB" => 1_048_576,
            "GB" => 1_000_000_000,
            "GIB" => 1_073_741_824,
            _ => 1
        };
        bytes = val * mult;
        return true;
    }

    private static string FormatBytes(double bytes)
    {
        if (bytes >= 1_073_741_824) return $"{bytes / 1_073_741_824:F2} GB";
        if (bytes >= 1_048_576) return $"{bytes / 1_048_576:F1} MB";
        if (bytes >= 1_024) return $"{bytes / 1_024:F0} KB";
        return $"{bytes:F0} B";
    }

    private static async Task ReadStreamAsync(StreamReader reader, Action<string> onLine, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(ct);
            if (line == null) break;
            if (!string.IsNullOrWhiteSpace(line))
                onLine(line);
        }
    }
}
