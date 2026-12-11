using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Pickers;
using Windows.UI;
using WinRT.Interop;
using YouTubeDownloader.WinUI3.Services;

namespace YouTubeDownloader.WinUI3;

public sealed record LibraryItem(string Name, string FullPath, string SizeText);

public sealed partial class MainWindow : Window
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadImage(IntPtr instance, string name, uint type, int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr parameter, IntPtr value);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);

    private IntPtr _smallIcon;
    private IntPtr _largeIcon;

    private void SetWindowIcon(string iconPath)
    {
        if (!File.Exists(iconPath)) return;
        AppWindow.SetIcon(iconPath);
        var window = WindowNative.GetWindowHandle(this);
        _smallIcon = LoadImage(IntPtr.Zero, iconPath, 1, 16, 16, 0x10);
        _largeIcon = LoadImage(IntPtr.Zero, iconPath, 1, 48, 48, 0x10);
        if (_smallIcon != IntPtr.Zero) SendMessage(window, 0x0080, IntPtr.Zero, _smallIcon);
        if (_largeIcon != IntPtr.Zero) SendMessage(window, 0x0080, new IntPtr(1), _largeIcon);
        Closed += (_, _) =>
        {
            if (_smallIcon != IntPtr.Zero) DestroyIcon(_smallIcon);
            if (_largeIcon != IntPtr.Zero) DestroyIcon(_largeIcon);
        };
    }

    private static readonly SolidColorBrush StormGreyBrush = new(Color.FromArgb(255, 112, 128, 144));
    private static readonly SolidColorBrush WhiteSmokeBrush = new(Color.FromArgb(255, 245, 245, 245));

    private readonly DownloaderService _downloader = new();
    private CancellationTokenSource? _cts;
    private string _downloadDirectory;
    private string? _activeUrl;
    private bool _isDownloading;
    private bool _isPaused;
    private bool _isInitialized;
    private DownloadMode _selectedMode = DownloadMode.Video;
    private List<string> _allSupportedSites = new();
    private string? _selectedOtherSite;
    private readonly List<string> _sessionLog = new();

    public MainWindow()
    {
        InitializeComponent();
        _isInitialized = true;

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.Resize(new Windows.Graphics.SizeInt32(860, 580));

        var icoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
        SetWindowIcon(icoPath);

        var stormGrey = Color.FromArgb(255, 112, 128, 144);
        var whiteSmoke = Color.FromArgb(255, 245, 245, 245);
        var titleBar = AppWindow.TitleBar;
        titleBar.ButtonBackgroundColor = whiteSmoke;
        titleBar.ButtonForegroundColor = stormGrey;
        titleBar.ButtonInactiveBackgroundColor = whiteSmoke;
        titleBar.ButtonInactiveForegroundColor = stormGrey;
        titleBar.ButtonHoverBackgroundColor = stormGrey;
        titleBar.ButtonHoverForegroundColor = whiteSmoke;

        _downloadDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads",
            "YouTubeDownloader");
        Directory.CreateDirectory(_downloadDirectory);

        UpdateNavHighlight(isLibrary: false);
        UpdateCustomizerUI();
        LoadSupportedSites();
        _ = RunBackgroundAutoUpdateAsync();
    }

    private async Task RunBackgroundAutoUpdateAsync()
    {
        await Task.Delay(1500);
        await _downloader.AutoUpdateIfDueAsync();
    }

    private void LoadSupportedSites()
    {
        var sitesPath = Path.Combine(AppContext.BaseDirectory, "Assets", "supported_sites.txt");
        if (File.Exists(sitesPath))
        {
            _allSupportedSites = File.ReadAllLines(sitesPath)
                .Select(l => l.Trim())
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToList();
        }
        FilterSupportedSites(string.Empty);
    }

    private void FilterSupportedSites(string query)
    {
        var filtered = string.IsNullOrWhiteSpace(query)
            ? _allSupportedSites
            : _allSupportedSites
                .Where(s => s.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();

        SitesListView.ItemsSource = filtered;
        SiteCountTextBlock.Text = $"{filtered.Count:N0} supported sites (yt-dlp)";
    }

    private void SiteSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        FilterSupportedSites(SiteSearchTextBox.Text);
    }

    private void SitesListView_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not string siteName)
            return;

        _selectedOtherSite = siteName;
        SitesFlyout.Hide();

        // Switch to Downloader view for this selected site
        DownloaderView.Visibility = Visibility.Visible;
        LibraryView.Visibility = Visibility.Collapsed;
        UpdateNavHighlight(isLibrary: false);
        ApplySelectedSiteUI();
    }

    private void ApplySelectedSiteUI()
    {
        if (string.IsNullOrEmpty(_selectedOtherSite))
        {
            SitesDropdownText.Text = "Other Sites";
            SitesDropdownButton.Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255));
            SitesDropdownText.Foreground = new SolidColorBrush(Color.FromArgb(255, 44, 62, 80));
            SitesDropdownIcon.Foreground = new SolidColorBrush(Color.FromArgb(255, 78, 107, 138));
            SitesDropdownChevron.Foreground = new SolidColorBrush(Color.FromArgb(255, 100, 116, 139));

            UrlTextBox.PlaceholderText = "Paste video, audio, or playlist link here...";
            HeroTitleTextBlock.Text = "Download Videos & Audio";
            HeroSubtitleTextBlock.Text = "Paste a video, audio, or playlist link above and click Download.";
        }
        else
        {
            SitesDropdownText.Text = _selectedOtherSite;
            SitesDropdownButton.Background = new SolidColorBrush(Color.FromArgb(255, 78, 107, 138));
            SitesDropdownText.Foreground = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255));
            SitesDropdownIcon.Foreground = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255));
            SitesDropdownChevron.Foreground = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255));

            UrlTextBox.PlaceholderText = $"Paste {_selectedOtherSite} link here...";
            HeroTitleTextBlock.Text = $"Download from {_selectedOtherSite}";
            HeroSubtitleTextBlock.Text = $"Paste a {_selectedOtherSite} link above, pick Video/Audio options, and click Download.";
        }
    }

    private void DownloaderNavButton_Click(object sender, RoutedEventArgs e)
    {
        _selectedOtherSite = null;
        ApplySelectedSiteUI();
        DownloaderView.Visibility = Visibility.Visible;
        LibraryView.Visibility = Visibility.Collapsed;
        UpdateNavHighlight(isLibrary: false);
    }

    private void LibraryNavButton_Click(object sender, RoutedEventArgs e)
    {
        DownloaderView.Visibility = Visibility.Collapsed;
        LibraryView.Visibility = Visibility.Visible;
        UpdateNavHighlight(isLibrary: true);
        RefreshLibrary();
    }

    private void UpdateNavHighlight(bool isLibrary)
    {
        DownloaderNavButton.Background = isLibrary ? new SolidColorBrush(Color.FromArgb(255, 248, 250, 252)) : new SolidColorBrush(Color.FromArgb(255, 78, 107, 138));
        DownloaderNavText.Foreground = isLibrary ? new SolidColorBrush(Color.FromArgb(255, 44, 62, 80)) : new SolidColorBrush(Color.FromArgb(255, 255, 255, 255));
        DownloaderNavIcon.Foreground = isLibrary ? new SolidColorBrush(Color.FromArgb(255, 78, 107, 138)) : new SolidColorBrush(Color.FromArgb(255, 255, 255, 255));

        LibraryNavButton.Background = isLibrary ? new SolidColorBrush(Color.FromArgb(255, 78, 107, 138)) : new SolidColorBrush(Color.FromArgb(255, 248, 250, 252));
        LibraryNavText.Foreground = isLibrary ? new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)) : new SolidColorBrush(Color.FromArgb(255, 44, 62, 80));
        LibraryNavIcon.Foreground = isLibrary ? new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)) : new SolidColorBrush(Color.FromArgb(255, 78, 107, 138));
    }

    private void ModeTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string modeStr && Enum.TryParse<DownloadMode>(modeStr, out var mode))
        {
            _selectedMode = mode;
            UpdateCustomizerUI();
        }
    }

    private void CustomizerSelection_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized)
            return;
        UpdateCustomizerUI();
    }

    private void UpdateCustomizerUI()
    {
        if (!_isInitialized)
            return;

        StyleModeTab(ModeVideoTab, _selectedMode == DownloadMode.Video);
        StyleModeTab(ModeAudioTab, _selectedMode == DownloadMode.Audio);
        StyleModeTab(ModePlaylistTab, _selectedMode == DownloadMode.Playlist);

        bool isPlaylist = _selectedMode == DownloadMode.Playlist;
        bool playlistAsAudio = (PlaylistTypeComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "audio";
        bool showAudio = _selectedMode == DownloadMode.Audio || (isPlaylist && playlistAsAudio);

        PlaylistOptionsPanel.Visibility = isPlaylist ? Visibility.Visible : Visibility.Collapsed;
        VideoOptionsPanel.Visibility = showAudio ? Visibility.Collapsed : Visibility.Visible;
        AudioOptionsPanel.Visibility = showAudio ? Visibility.Visible : Visibility.Collapsed;

        var opts = GetCurrentDownloadOptions();
        if (showAudio)
        {
            var prefix = isPlaylist ? "Playlist • " : "";
            CustomizerSummaryText.Text = $"{prefix}{opts.AudioFormat.ToUpperInvariant()} • {opts.AudioBitDepth}b/{opts.AudioSampleRateKhz}k";
        }
        else
        {
            var prefix = isPlaylist ? "Playlist • " : "";
            var qual = opts.VideoQuality.Equals("best", StringComparison.OrdinalIgnoreCase) ? "Best" : opts.VideoQuality;
            CustomizerSummaryText.Text = $"{prefix}{opts.VideoFormat.ToUpperInvariant()} • {qual}";
        }
    }

    private static void StyleModeTab(Button btn, bool active)
    {
        btn.Background = active ? StormGreyBrush : WhiteSmokeBrush;
        btn.Foreground = active ? WhiteSmokeBrush : StormGreyBrush;
        if (btn.Content is TextBlock tb)
            tb.Foreground = active ? WhiteSmokeBrush : StormGreyBrush;
    }

    private DownloadOptions GetCurrentDownloadOptions()
    {
        var videoFmt = (VideoFormatComboBox?.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "mp4";
        var videoQual = (VideoQualityComboBox?.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "best";
        var audioFmt = (AudioFormatComboBox?.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "mp3";
        var audioBits = (AudioBitDepthComboBox?.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "24";
        var audioKhz = (AudioSampleRateComboBox?.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "48";
        var playlistAudio = (PlaylistTypeComboBox?.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "audio";

        return new DownloadOptions(
            Mode: _selectedMode,
            VideoFormat: videoFmt,
            VideoQuality: videoQual,
            AudioFormat: audioFmt,
            AudioBitDepth: audioBits,
            AudioSampleRateKhz: audioKhz,
            PlaylistAsAudio: playlistAudio);
    }

    private void ResetToDefaultOptions()
    {
        bool isPlaylist = _selectedMode == DownloadMode.Playlist;
        bool playlistAsAudio = (PlaylistTypeComboBox?.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "audio";
        bool isAudio = _selectedMode == DownloadMode.Audio || (isPlaylist && playlistAsAudio);

        if (isAudio)
        {
            if (AudioFormatComboBox != null) AudioFormatComboBox.SelectedIndex = 0; // .mp3
            if (AudioBitDepthComboBox != null) AudioBitDepthComboBox.SelectedIndex = 0; // 24-bit
            if (AudioSampleRateComboBox != null) AudioSampleRateComboBox.SelectedIndex = 2; // 48 kHz
        }
        else
        {
            if (VideoFormatComboBox != null) VideoFormatComboBox.SelectedIndex = 0; // .mp4
            if (VideoQualityComboBox != null) VideoQualityComboBox.SelectedIndex = 0; // Best Available
        }

        UpdateCustomizerUI();
    }

    private async void InfoButton_Click(object sender, RoutedEventArgs e)
    {
        var panel = new StackPanel
        {
            Spacing = 10,
            Background = WhiteSmokeBrush,
            Children =
            {
                new TextBlock
                {
                    Text = "Developed by Aryan Das",
                    FontSize = 16,
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    Foreground = StormGreyBrush
                },
                new TextBlock
                {
                    Text = "Follow me on my socials:",
                    FontSize = 13,
                    Foreground = StormGreyBrush,
                    Margin = new Thickness(0, 4, 0, 0)
                },
                CreateSocialLink("LinkedIn  @iam-aryandas", "https://www.linkedin.com/in/iam-aryandas"),
                CreateSocialLink("GitHub  @aryandas079", "https://github.com/aryandas079"),
                CreateSocialLink("Instagram  @iam_aryandas", "https://www.instagram.com/iam_aryandas")
            }
        };

        var dialog = new ContentDialog
        {
            Title = "About",
            Content = panel,
            CloseButtonText = "Close",
            DefaultButton = ContentDialogButton.Close,
            Background = WhiteSmokeBrush,
            Foreground = StormGreyBrush,
            XamlRoot = Content.XamlRoot
        };

        await dialog.ShowAsync();
    }

    private static HyperlinkButton CreateSocialLink(string label, string url)
    {
        return new HyperlinkButton
        {
            Content = label,
            NavigateUri = new Uri(url),
            Foreground = StormGreyBrush,
            Padding = new Thickness(0, 2, 0, 2)
        };
    }

    private async void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var pathBox = new TextBox
        {
            Text = _downloadDirectory,
            IsReadOnly = true,
            Background = WhiteSmokeBrush,
            Foreground = StormGreyBrush,
            BorderBrush = StormGreyBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8)
        };

        var browseBtn = new Button
        {
            Content = "Choose Folder...",
            Background = StormGreyBrush,
            Foreground = WhiteSmokeBrush,
            CornerRadius = new CornerRadius(8),
            HorizontalAlignment = HorizontalAlignment.Left
        };

        browseBtn.Click += async (_, _) =>
        {
            var picker = new FolderPicker
            {
                SuggestedStartLocation = PickerLocationId.Downloads
            };
            picker.FileTypeFilter.Add("*");

            var hwnd = WindowNative.GetWindowHandle(this);
            InitializeWithWindow.Initialize(picker, hwnd);

            var folder = await picker.PickSingleFolderAsync();
            if (folder != null)
            {
                pathBox.Text = folder.Path;
            }
        };

        var versionText = new TextBlock
        {
            Text = "Checking yt-dlp version...",
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromArgb(255, 100, 116, 139))
        };

        var updateYtDlpBtn = new Button
        {
            Content = "Update yt-dlp Now",
            Background = new SolidColorBrush(Color.FromArgb(255, 78, 107, 138)),
            Foreground = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
            CornerRadius = new CornerRadius(8)
        };

        var updateFfmpegBtn = new Button
        {
            Content = "Update FFmpeg Now",
            Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
            Foreground = new SolidColorBrush(Color.FromArgb(255, 44, 62, 80)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(255, 203, 213, 225)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8)
        };

        updateYtDlpBtn.Click += async (_, _) =>
        {
            updateYtDlpBtn.IsEnabled = false;
            updateFfmpegBtn.IsEnabled = false;
            versionText.Text = "Downloading latest yt-dlp...";
            try
            {
                await _downloader.DownloadLatestYtDlpAsync();
                var ver = await _downloader.GetYtDlpVersionAsync();
                versionText.Text = $"yt-dlp version: {ver} (up to date)";
            }
            catch (Exception ex)
            {
                versionText.Text = $"yt-dlp update failed: {ex.Message}";
            }
            finally
            {
                updateYtDlpBtn.IsEnabled = true;
                updateFfmpegBtn.IsEnabled = true;
            }
        };

        updateFfmpegBtn.Click += async (_, _) =>
        {
            updateYtDlpBtn.IsEnabled = false;
            updateFfmpegBtn.IsEnabled = false;
            versionText.Text = "Downloading latest FFmpeg...";
            try
            {
                await _downloader.DownloadLatestFfmpegAsync();
                var ver = await _downloader.GetYtDlpVersionAsync();
                versionText.Text = $"yt-dlp: {ver} • FFmpeg: updated";
            }
            catch (Exception ex)
            {
                versionText.Text = $"FFmpeg update failed: {ex.Message}";
            }
            finally
            {
                updateYtDlpBtn.IsEnabled = true;
                updateFfmpegBtn.IsEnabled = true;
            }
        };

        _ = Task.Run(async () =>
        {
            var ver = await _downloader.GetYtDlpVersionAsync();
            var hasFfmpeg = _downloader.FindExecutable("ffmpeg.exe") != null;
            DispatcherQueue.TryEnqueue(() => versionText.Text = $"yt-dlp: {ver} • FFmpeg: {(hasFfmpeg ? "ready" : "auto-install")}");
        });

        var engineButtonsRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children = { updateYtDlpBtn, updateFfmpegBtn }
        };

        var panel = new StackPanel
        {
            Spacing = 12,
            Background = WhiteSmokeBrush,
            Children =
            {
                new TextBlock
                {
                    Text = "Download Directory",
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    Foreground = StormGreyBrush
                },
                pathBox,
                browseBtn,
                new Border
                {
                    Height = 1,
                    Background = new SolidColorBrush(Color.FromArgb(255, 203, 213, 225)),
                    Margin = new Thickness(0, 4, 0, 4)
                },
                new TextBlock
                {
                    Text = "Downloader Engines (yt-dlp & FFmpeg)",
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    Foreground = StormGreyBrush
                },
                versionText,
                engineButtonsRow
            }
        };

        var dialog = new ContentDialog
        {
            Title = "Settings",
            Content = panel,
            PrimaryButtonText = "Save",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            Background = WhiteSmokeBrush,
            Foreground = StormGreyBrush,
            XamlRoot = Content.XamlRoot
        };

        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(pathBox.Text))
        {
            _downloadDirectory = pathBox.Text;
            Directory.CreateDirectory(_downloadDirectory);
            if (LibraryView.Visibility == Visibility.Visible)
                RefreshLibrary();
        }
    }

    private async void DownloadButton_Click(object sender, RoutedEventArgs e)
    {
        var url = UrlTextBox.Text?.Trim();
        if (string.IsNullOrEmpty(url))
        {
            ShowNotice("Please paste a valid video, audio, or playlist link.");
            return;
        }

        _activeUrl = url;
        _isPaused = false;
        await StartDownloadAsync(url);
    }

    private async Task StartDownloadAsync(string url)
    {
        HideNotice();
        _isDownloading = true;
        DownloadButton.IsEnabled = false;
        CustomizerButton.IsEnabled = false;
        UrlTextBox.IsEnabled = false;
        DownloaderHeroState.Visibility = Visibility.Collapsed;
        ActiveDownloadCard.Visibility = Visibility.Visible;
        PauseResumeButton.IsEnabled = true;
        PauseResumeIcon.Glyph = "\uE769";
        ToolTipService.SetToolTip(PauseResumeButton, "Pause");

        _cts = new CancellationTokenSource();
        var options = GetCurrentDownloadOptions();
        _sessionLog.Clear();
        FullLogTextBox.Text = string.Empty;

        var progress = new Progress<DownloadProgressInfo>(info =>
        {
            FileNameTextBlock.Text = info.FileName;
            DownloadProgressBar.IsIndeterminate = info.IsIndeterminate;
            DownloadProgressBar.Value = info.Percentage;
            PercentTextBlock.Text = $"{info.Percentage:F0}%";
            SizeTextBlock.Text = info.SizeStatus;
            SpeedTextBlock.Text = info.SpeedText;

            if (info.IsCompleted)
            {
                PauseResumeButton.IsEnabled = false;
            }
        });

        try
        {
            await _downloader.DownloadAsync(
                url,
                _downloadDirectory,
                options,
                progress,
                line => DispatcherQueue.TryEnqueue(() =>
                {
                    _sessionLog.Add(line);
                }),
                _cts.Token);
        }
        catch (OperationCanceledException)
        {
            if (_isPaused)
            {
                SpeedTextBlock.Text = "Paused";
            }
            else
            {
                ActiveDownloadCard.Visibility = Visibility.Collapsed;
                DownloaderHeroState.Visibility = Visibility.Visible;
            }
        }
        catch (FormatNotAvailableException)
        {
            ActiveDownloadCard.Visibility = Visibility.Collapsed;
            DownloaderHeroState.Visibility = Visibility.Visible;
            _isDownloading = false;
            DownloadButton.IsEnabled = true;
            CustomizerButton.IsEnabled = true;
            UrlTextBox.IsEnabled = true;

            var dialog = new ContentDialog
            {
                Title = "Setting Not Available",
                Content = new TextBlock
                {
                    Text = "Selected setting is not available, keep it default?",
                    Foreground = new SolidColorBrush(Color.FromArgb(255, 44, 62, 80)),
                    TextWrapping = TextWrapping.Wrap
                },
                PrimaryButtonText = "Keep Default",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Primary,
                Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
                Foreground = new SolidColorBrush(Color.FromArgb(255, 44, 62, 80)),
                XamlRoot = Content.XamlRoot
            };

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                ResetToDefaultOptions();
                await StartDownloadAsync(url);
            }
        }
        catch (Exception ex)
        {
            ShowNotice($"Error: {ex.Message}");
            ActiveDownloadCard.Visibility = Visibility.Collapsed;
            DownloaderHeroState.Visibility = Visibility.Visible;
        }
        finally
        {
            _isDownloading = false;
            if (!_isPaused)
            {
                DownloadButton.IsEnabled = true;
                CustomizerButton.IsEnabled = true;
                UrlTextBox.IsEnabled = true;
            }
            _cts?.Dispose();
            _cts = null;
        }
    }

    private async void PauseResumeButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isDownloading && !_isPaused)
        {
            _isPaused = true;
            _cts?.Cancel();
            PauseResumeIcon.Glyph = "\uE768";
            ToolTipService.SetToolTip(PauseResumeButton, "Resume");
            SpeedTextBlock.Text = "Paused";
        }
        else if (_isPaused && !string.IsNullOrEmpty(_activeUrl))
        {
            _isPaused = false;
            await StartDownloadAsync(_activeUrl);
        }
    }

    private void CancelCloseButton_Click(object sender, RoutedEventArgs e)
    {
        _isPaused = false;
        if (_isDownloading)
        {
            _cts?.Cancel();
        }
        else
        {
            ActiveDownloadCard.Visibility = Visibility.Collapsed;
            DownloaderHeroState.Visibility = Visibility.Visible;
            DownloadButton.IsEnabled = true;
            CustomizerButton.IsEnabled = true;
            UrlTextBox.IsEnabled = true;
        }
    }

    private void RefreshLibrary()
    {
        LibraryPathTextBlock.Text = _downloadDirectory;
        Directory.CreateDirectory(_downloadDirectory);

        var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".mp4", ".mkv", ".webm", ".mov", ".avi",
            ".mp3", ".wav", ".flac", ".m4a", ".aac", ".opus", ".ogg"
        };

        var files = new DirectoryInfo(_downloadDirectory)
            .GetFiles()
            .Where(f => extensions.Contains(f.Extension))
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .Select(f => new LibraryItem(f.Name, f.FullName, FormatFileSize(f.Length)))
            .ToList();

        LibraryListView.ItemsSource = files;
        EmptyLibraryState.Visibility = files.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OpenLibraryFolderButton_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(_downloadDirectory);
        Process.Start(new ProcessStartInfo
        {
            FileName = _downloadDirectory,
            UseShellExecute = true
        });
    }

    private void OpenLibraryItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string path && File.Exists(path))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }
    }

    private async void DeleteLibraryItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string path || !File.Exists(path))
            return;

        var fileName = Path.GetFileName(path);
        var dialog = new ContentDialog
        {
            Title = "Delete File",
            Content = new TextBlock
            {
                Text = $"Are you sure you want to delete \"{fileName}\"?",
                Foreground = StormGreyBrush,
                TextWrapping = TextWrapping.Wrap
            },
            PrimaryButtonText = "Delete",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            Background = WhiteSmokeBrush,
            Foreground = StormGreyBrush,
            XamlRoot = Content.XamlRoot
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            try
            {
                File.Delete(path);
                RefreshLibrary();
            }
            catch (Exception ex)
            {
                ShowNotice($"Could not delete file: {ex.Message}");
            }
        }
    }

    private void ShowNotice(string message)
    {
        NoticeTextBlock.Text = message;
        FullLogTextBox.Text = _sessionLog.Count > 0
            ? string.Join(Environment.NewLine, _sessionLog)
            : message;
        CopyLogButtonText.Text = "Copy Log";
        ErrorUpdateEngineText.Text = "Update Engines";
        ErrorUpdateEngineButton.IsEnabled = true;
        ErrorLogCard.Visibility = Visibility.Visible;
        DownloaderHeroState.Visibility = Visibility.Collapsed;
    }

    private void HideNotice()
    {
        ErrorLogCard.Visibility = Visibility.Collapsed;
    }

    private void DismissErrorButton_Click(object sender, RoutedEventArgs e)
    {
        HideNotice();
        if (ActiveDownloadCard.Visibility != Visibility.Visible)
            DownloaderHeroState.Visibility = Visibility.Visible;
    }

    private async void CopyLogButton_Click(object sender, RoutedEventArgs e)
    {
        var ver = await _downloader.GetYtDlpVersionAsync();
        var logText = $"Haze Media Download Log\nyt-dlp: {ver}\nOS: {Environment.OSVersion}\n\n{FullLogTextBox.Text}";
        var dataPackage = new DataPackage();
        dataPackage.SetText(logText);
        Clipboard.SetContent(dataPackage);
        CopyLogButtonText.Text = "Copied!";
    }

    private async void ErrorUpdateEngineButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorUpdateEngineButton.IsEnabled = false;
        ErrorUpdateEngineText.Text = "Updating...";
        try
        {
            await _downloader.DownloadLatestYtDlpAsync();
            await _downloader.EnsureFfmpegAsync(null, CancellationToken.None);
            var ver = await _downloader.GetYtDlpVersionAsync();
            ErrorUpdateEngineText.Text = $"Updated ({ver})";
        }
        catch (Exception ex)
        {
            ErrorUpdateEngineText.Text = "Update Failed";
            NoticeTextBlock.Text += $"{Environment.NewLine}Update error: {ex.Message}";
        }
        finally
        {
            ErrorUpdateEngineButton.IsEnabled = true;
        }
    }

    private static string FormatFileSize(long bytes)
    {
        if (bytes >= 1_073_741_824) return $"{bytes / 1_073_741_824.0:F2} GB";
        if (bytes >= 1_048_576) return $"{bytes / 1_048_576.0:F1} MB";
        if (bytes >= 1_024) return $"{bytes / 1_024.0:F0} KB";
        return $"{bytes} B";
    }
}
