using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace YouTubeDownloader.WinUI3.Services;

public enum MediaFormat
{
    Mp4Best,
    Mp4_1080p,
    Mp4_720p,
    Mp4_480p,
    Mp3_320kbps
}

public sealed record DownloadProgressInfo(
    double? Percentage,
    string StatusText,
    bool IsIndeterminate = false);

public sealed class DownloaderService
{
    private static readonly Regex ProgressRegex = new(
        @"\[download\]\s+(\d+(?:\.\d+)?)%\s+of\s+([^\s]+)(?:\s+at\s+([^\s]+))?(?:\s+ETA\s+([^\s]+))?",
        RegexOptions.Compiled);

    private static readonly HttpClient HttpClient = new();

    public string? FindExecutable(string exeName)
    {
        var baseDir = AppContext.BaseDirectory;
        var candidates = new List<string>
        {
            Path.Combine(baseDir, exeName),
            Path.Combine(baseDir, "tools", exeName)
        };

        // Walk up parent directories (useful when running from bin\x64\Debug\...)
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

        // Check PATH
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
        var existing = FindExecutable("yt-dlp.exe");
        if (existing != null)
            return existing;

        var toolsDir = Path.Combine(AppContext.BaseDirectory, "tools");
        Directory.CreateDirectory(toolsDir);
        var targetPath = Path.Combine(toolsDir, "yt-dlp.exe");

        progress?.Report(new DownloadProgressInfo(null, "Downloading yt-dlp.exe (first-time setup)...", true));

        const string url = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";
        using var response = await HttpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        await using var fs = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None);
        await response.Content.CopyToAsync(fs, ct);

        progress?.Report(new DownloadProgressInfo(null, "yt-dlp.exe ready.", false));
        return targetPath;
    }

    public async Task DownloadAsync(
        string url,
        string outputFolder,
        MediaFormat format,
        bool isPlaylist,
        IProgress<DownloadProgressInfo> progress,
        Action<string> logLine,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("Please enter a valid video or playlist URL.", nameof(url));

        Directory.CreateDirectory(outputFolder);

        var ytDlpPath = await EnsureYtDlpAsync(progress, ct);
        var ffmpegPath = FindExecutable("ffmpeg.exe");

        var args = BuildArguments(url.Trim(), outputFolder, format, isPlaylist, ffmpegPath);
        logLine($"> yt-dlp {args}");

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

        var stdoutTask = ReadStreamAsync(process.StandardOutput, line =>
        {
            logLine(line);
            var match = ProgressRegex.Match(line);
            if (match.Success && double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var pct))
            {
                var size = match.Groups[2].Value;
                var speed = match.Groups[3].Success ? match.Groups[3].Value : "";
                var eta = match.Groups[4].Success ? match.Groups[4].Value : "";
                var status = string.IsNullOrEmpty(speed)
                    ? $"Downloading... {pct:F1}% of {size}"
                    : $"Downloading... {pct:F1}% of {size} at {speed} (ETA {eta})";
                progress.Report(new DownloadProgressInfo(pct, status));
            }
            else if (line.Contains("[ExtractAudio]", StringComparison.OrdinalIgnoreCase) ||
                     line.Contains("[Merger]", StringComparison.OrdinalIgnoreCase))
            {
                progress.Report(new DownloadProgressInfo(null, "Processing & merging media...", true));
            }
        }, ct);

        var stderrTask = ReadStreamAsync(process.StandardError, line => logLine($"[stderr] {line}"), ct);

        await Task.WhenAll(stdoutTask, stderrTask, process.WaitForExitAsync(ct));

        if (ct.IsCancellationRequested)
            throw new OperationCanceledException(ct);

        if (process.ExitCode != 0)
            throw new InvalidOperationException($"yt-dlp exited with code {process.ExitCode}. Check the log for details.");

        progress.Report(new DownloadProgressInfo(100, "Download completed!"));
    }

    private static string BuildArguments(string url, string outputFolder, MediaFormat format, bool isPlaylist, string? ffmpegPath)
    {
        var outTemplate = Path.Combine(outputFolder, "%(title)s.%(ext)s");
        var parts = new List<string>
        {
            "--newline",
            "--windows-filenames",
            "--retries 10",
            "--fragment-retries 10",
            isPlaylist ? "--yes-playlist --ignore-errors" : "--no-playlist",
            $"--output \"{outTemplate}\""
        };

        if (!string.IsNullOrEmpty(ffmpegPath))
        {
            var ffmpegDir = Path.GetDirectoryName(ffmpegPath)!;
            parts.Add($"--ffmpeg-location \"{ffmpegDir}\"");
        }

        switch (format)
        {
            case MediaFormat.Mp3_320kbps:
                parts.Add("-f \"bestaudio/best\"");
                parts.Add("-x --audio-format mp3 --audio-quality 320K --embed-metadata");
                break;
            case MediaFormat.Mp4Best:
                parts.Add("-f \"bestvideo[ext=mp4]+bestaudio[ext=m4a]/bestvideo+bestaudio/best\"");
                parts.Add("--merge-output-format mp4 --embed-metadata");
                break;
            case MediaFormat.Mp4_1080p:
                parts.Add("-f \"bestvideo[height<=1080][ext=mp4]+bestaudio[ext=m4a]/bestvideo[height<=1080]+bestaudio/best[height<=1080]\"");
                parts.Add("--merge-output-format mp4 --embed-metadata");
                break;
            case MediaFormat.Mp4_720p:
                parts.Add("-f \"bestvideo[height<=720][ext=mp4]+bestaudio[ext=m4a]/bestvideo[height<=720]+bestaudio/best[height<=720]\"");
                parts.Add("--merge-output-format mp4 --embed-metadata");
                break;
            case MediaFormat.Mp4_480p:
                parts.Add("-f \"bestvideo[height<=480][ext=mp4]+bestaudio[ext=m4a]/bestvideo[height<=480]+bestaudio/best[height<=480]\"");
                parts.Add("--merge-output-format mp4 --embed-metadata");
                break;
        }

        parts.Add($"\"{url}\"");
        return string.Join(" ", parts);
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
