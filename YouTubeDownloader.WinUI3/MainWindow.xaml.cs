using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Pickers;
using WinRT.Interop;
using YouTubeDownloader.WinUI3.Services;

namespace YouTubeDownloader.WinUI3;

public sealed partial class MainWindow : Window
{
    private readonly DownloaderService _downloader = new();
    private CancellationTokenSource? _cts;

    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        AppWindow.Resize(new Windows.Graphics.SizeInt32(840, 720));

        var defaultDownloads = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads",
            "YouTubeDownloader");
        FolderTextBox.Text = defaultDownloads;

        var ffmpegFound = _downloader.FindExecutable("ffmpeg.exe") != null;
        var ytdlpFound = _downloader.FindExecutable("yt-dlp.exe") != null;
        FfmpegBadgeText.Text = ffmpegFound ? "ffmpeg: ready" : "ffmpeg: missing";
        YtDlpBadgeText.Text = ytdlpFound ? "yt-dlp: ready" : "yt-dlp: auto";
        StatusTextBlock.Text = "Ready to download.";
    }

    private async void PasteButton_Click(object sender, RoutedEventArgs e)
    {
        var package = Clipboard.GetContent();
        if (package.Contains(StandardDataFormats.Text))
        {
            var text = await package.GetTextAsync();
            UrlTextBox.Text = text.Trim();
        }
    }

    private async void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FolderPicker();
        picker.SuggestedStartLocation = PickerLocationId.Downloads;
        picker.FileTypeFilter.Add("*");

        var hwnd = WindowNative.GetWindowHandle(this);
        InitializeWithWindow.Initialize(picker, hwnd);

        var folder = await picker.PickSingleFolderAsync();
        if (folder != null)
        {
            FolderTextBox.Text = folder.Path;
        }
    }

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var path = FolderTextBox.Text;
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        });
    }

    private async void DownloadButton_Click(object sender, RoutedEventArgs e)
    {
        var url = UrlTextBox.Text?.Trim();
        if (string.IsNullOrEmpty(url))
        {
            StatusTextBlock.Text = "Please enter a YouTube URL first.";
            return;
        }

        var selectedItem = FormatComboBox.SelectedItem as ComboBoxItem;
        var formatTag = selectedItem?.Tag?.ToString() ?? "Mp4Best";
        var format = Enum.Parse<MediaFormat>(formatTag);

        SetDownloadingState(true);
        LogTextBox.Text = string.Empty;
        _cts = new CancellationTokenSource();

        var progress = new Progress<DownloadProgressInfo>(info =>
        {
            StatusTextBlock.Text = info.StatusText;
            DownloadProgressBar.IsIndeterminate = info.IsIndeterminate;
            if (info.Percentage.HasValue)
            {
                DownloadProgressBar.Value = info.Percentage.Value;
                PercentTextBlock.Text = $"{info.Percentage.Value:F0}%";
            }
            else
            {
                PercentTextBlock.Text = string.Empty;
            }
        });

        try
        {
            await _downloader.DownloadAsync(
                url,
                FolderTextBox.Text,
                format,
                PlaylistToggle.IsOn,
                progress,
                line => DispatcherQueue.TryEnqueue(() =>
                {
                    LogTextBox.Text += line + Environment.NewLine;
                }),
                _cts.Token);
        }
        catch (OperationCanceledException)
        {
            StatusTextBlock.Text = "Download cancelled.";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Error: {ex.Message}";
        }
        finally
        {
            SetDownloadingState(false);
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        _cts?.Cancel();
        CancelButton.IsEnabled = false;
        StatusTextBlock.Text = "Cancelling...";
    }

    private void SetDownloadingState(bool isDownloading)
    {
        DownloadButton.IsEnabled = !isDownloading;
        CancelButton.IsEnabled = isDownloading;
        UrlTextBox.IsEnabled = !isDownloading;
        FormatComboBox.IsEnabled = !isDownloading;
        PlaylistToggle.IsEnabled = !isDownloading;
        BrowseButton.IsEnabled = !isDownloading;

        DownloadProgressBar.Visibility = isDownloading ? Visibility.Visible : Visibility.Collapsed;
        if (!isDownloading)
        {
            DownloadProgressBar.IsIndeterminate = false;
            DownloadProgressBar.Value = 0;
        }
    }
}
