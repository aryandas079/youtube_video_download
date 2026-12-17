using System.Diagnostics;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Pickers;
using Windows.UI;
using Windows.UI.ViewManagement;
using WinRT.Interop;
using YouTubeDownloader.WinUI3.Services;

namespace YouTubeDownloader.WinUI3;

public sealed record LibraryItem(string Name, string FullPath, string SizeText);

public enum AppTab
{
    Downloader,
    Library,
    About,
    Settings
}

public enum AppThemeMode
{
    Light,
    Dark,
    Tinted
}

public sealed partial class MainWindow : Window
{
    private readonly DownloaderService _downloader = new();
    private readonly UISettings _uiSettings = new();
    private CancellationTokenSource? _cts;
    private string _downloadDirectory;
    private string? _activeUrl;
    private bool _isDownloading;
    private bool _isPaused;
    private readonly bool _isInitialized;
    private DownloadMode _selectedMode = DownloadMode.Video;
    private List<string> _allSupportedSites = new();
    private string? _selectedOtherSite;
    private readonly List<string> _sessionLog = new();
    private AppTab _currentTab = AppTab.Downloader;
    private AppThemeMode _themeMode = AppThemeMode.Light;

    private static string SettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "HazeMediaDownload",
        "settings.txt");

    public MainWindow()
    {
        InitializeComponent();
        _isInitialized = true;

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.Resize(new Windows.Graphics.SizeInt32(900, 620));
        AppWindow.Changed += (_, args) =>
        {
            if (!args.DidSizeChange) return;
            var size = AppWindow.Size;
            var w = Math.Max(760, size.Width);
            var h = Math.Max(520, size.Height);
            if (w != size.Width || h != size.Height)
                AppWindow.Resize(new Windows.Graphics.SizeInt32(w, h));
        };

        var icoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
        if (File.Exists(icoPath))
            AppWindow.SetIcon(icoPath);

        _downloadDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads",
            "HazeMediaDownload");

        LoadUserSettings();
        Directory.CreateDirectory(_downloadDirectory);

        _uiSettings.ColorValuesChanged += (_, _) =>
        {
            DispatcherQueue.TryEnqueue(() => ApplyTheme(_themeMode));
        };

        ApplyTheme(_themeMode);
        SwitchTab(AppTab.Downloader);
        UpdateCustomizerUI();
        LoadSupportedSites();
        _ = RunBackgroundAutoUpdateAsync();
    }

    private Color GetSystemAccentColor()
    {
        try
        {
            return _uiSettings.GetColorValue(UIColorType.Accent);
        }
        catch
        {
            return Color.FromArgb(255, 0, 120, 212);
        }
    }

    private Color GetSystemAccentLightColor()
    {
        try
        {
            return _uiSettings.GetColorValue(UIColorType.AccentLight2);
        }
        catch
        {
            return Color.FromArgb(255, 96, 165, 250);
        }
    }

    private static Color BlendColor(Color baseColor, Color tintColor, double ratio)
    {
        byte r = (byte)Math.Clamp(baseColor.R + (tintColor.R - baseColor.R) * ratio, 0, 255);
        byte g = (byte)Math.Clamp(baseColor.G + (tintColor.G - baseColor.G) * ratio, 0, 255);
        byte b = (byte)Math.Clamp(baseColor.B + (tintColor.B - baseColor.B) * ratio, 0, 255);
        return Color.FromArgb(255, r, g, b);
    }

    private void ApplyTheme(AppThemeMode mode)
    {
        _themeMode = mode;
        var accent = GetSystemAccentColor();

        bool useDarkBase = mode == AppThemeMode.Dark;
        if (mode == AppThemeMode.Tinted)
        {
            // Match OS dark/light preference if available, tinted with system accent
            var bg = _uiSettings.GetColorValue(UIColorType.Background);
            useDarkBase = (bg.R + bg.G + bg.B) < 384;
        }

        RootGrid.RequestedTheme = useDarkBase ? ElementTheme.Dark : ElementTheme.Light;

        Color pageBg;
        Color navBg;
        Color titleFg;
        if (mode == AppThemeMode.Tinted)
        {
            var basePage = useDarkBase ? Color.FromArgb(255, 18, 22, 28) : Color.FromArgb(255, 244, 247, 251);
            var baseNav = useDarkBase ? Color.FromArgb(255, 24, 30, 38) : Color.FromArgb(255, 250, 252, 255);
            pageBg = BlendColor(basePage, accent, useDarkBase ? 0.16 : 0.12);
            navBg = BlendColor(baseNav, accent, useDarkBase ? 0.12 : 0.08);
            titleFg = useDarkBase ? Colors.White : Color.FromArgb(255, 30, 41, 59);
        }
        else if (useDarkBase)
        {
            pageBg = Color.FromArgb(255, 18, 22, 28);
            navBg = Color.FromArgb(255, 25, 30, 38);
            titleFg = Colors.White;
        }
        else
        {
            pageBg = Color.FromArgb(255, 245, 248, 251);
            navBg = Colors.White;
            titleFg = Color.FromArgb(255, 44, 62, 80);
        }

        RootGrid.Background = new SolidColorBrush(pageBg);
        TopNavBar.Background = new SolidColorBrush(navBg);
        AppTitleBar.Background = new SolidColorBrush(navBg);

        var titleBar = AppWindow.TitleBar;
        titleBar.ButtonBackgroundColor = navBg;
        titleBar.ButtonForegroundColor = titleFg;
        titleBar.ButtonInactiveBackgroundColor = navBg;
        titleBar.ButtonInactiveForegroundColor = titleFg;
        titleBar.ButtonHoverBackgroundColor = accent;
        titleBar.ButtonHoverForegroundColor = Colors.White;

        UpdateNavHighlight();
        UpdateThemeSelectorUI();
        UpdateCustomizerUI();
        ApplySelectedSiteUI();
    }

    private void UpdateThemeSelectorUI()
    {
        if (ThemeLightButton == null || ThemeDarkButton == null || ThemeTintedButton == null)
            return;

        StylePillButton(ThemeLightButton, _themeMode == AppThemeMode.Light);
        StylePillButton(ThemeDarkButton, _themeMode == AppThemeMode.Dark);
        StylePillButton(ThemeTintedButton, _themeMode == AppThemeMode.Tinted);
    }

    private void StylePillButton(Button btn, bool active)
    {
        var accent = GetSystemAccentColor();
        if (active)
        {
            btn.Background = new SolidColorBrush(accent);
            btn.Foreground = new SolidColorBrush(Colors.White);
        }
        else
        {
            btn.Background = new SolidColorBrush(Colors.Transparent);
            btn.ClearValue(Control.ForegroundProperty);
        }
    }

    private void ThemeOption_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string modeStr && Enum.TryParse<AppThemeMode>(modeStr, out var mode))
        {
            ApplyTheme(mode);
            SaveUserSettings();
        }
    }

    private void LoadUserSettings()
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
                return;

            foreach (var line in File.ReadAllLines(SettingsFilePath))
            {
                var idx = line.IndexOf('=');
                if (idx <= 0) continue;
                var key = line[..idx].Trim();
                var val = line[(idx + 1)..].Trim();

                if (key == "DownloadDirectory" && !string.IsNullOrWhiteSpace(val))
                    _downloadDirectory = val;
                else if (key == "ThemeMode" && Enum.TryParse<AppThemeMode>(val, out var mode))
                    _themeMode = mode;
            }
        }
        catch { /* ignore */ }
    }

    private void SaveUserSettings()
    {
        try
        {
            var dir = Path.GetDirectoryName(SettingsFilePath)!;
            Directory.CreateDirectory(dir);
            File.WriteAllLines(SettingsFilePath, new[]
            {
                $"DownloadDirectory={_downloadDirectory}",
                $"ThemeMode={_themeMode}"
            });
        }
        catch { /* ignore */ }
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

        SwitchTab(AppTab.Downloader);
        ApplySelectedSiteUI();
    }

    private void ApplySelectedSiteUI()
    {
        if (!_isInitialized)
            return;

        var accent = GetSystemAccentColor();
        if (string.IsNullOrEmpty(_selectedOtherSite))
        {
            SitesDropdownText.Text = "Other Sites";
            SitesDropdownButton.ClearValue(Control.BackgroundProperty);
            SitesDropdownText.ClearValue(TextBlock.ForegroundProperty);
            SitesDropdownIcon.Foreground = new SolidColorBrush(accent);
            SitesDropdownChevron.ClearValue(FontIcon.ForegroundProperty);

            UrlTextBox.PlaceholderText = "Paste video, audio, or playlist link here...";
            HeroTitleTextBlock.Text = "Download Videos & Audio";
            HeroSubtitleTextBlock.Text = "Paste a video, audio, or playlist link above and click Download.";
        }
        else
        {
            SitesDropdownText.Text = _selectedOtherSite;
            SitesDropdownButton.Background = new SolidColorBrush(accent);
            SitesDropdownText.Foreground = new SolidColorBrush(Colors.White);
            SitesDropdownIcon.Foreground = new SolidColorBrush(Colors.White);
            SitesDropdownChevron.Foreground = new SolidColorBrush(Colors.White);

            UrlTextBox.PlaceholderText = $"Paste {_selectedOtherSite} link here...";
            HeroTitleTextBlock.Text = $"Download from {_selectedOtherSite}";
            HeroSubtitleTextBlock.Text = $"Paste a {_selectedOtherSite} link above, pick Video/Audio options, and click Download.";
        }
    }

    private void SwitchTab(AppTab tab)
    {
        _currentTab = tab;

        DownloaderView.Visibility = tab == AppTab.Downloader ? Visibility.Visible : Visibility.Collapsed;
        LibraryView.Visibility = tab == AppTab.Library ? Visibility.Visible : Visibility.Collapsed;
        AboutView.Visibility = tab == AppTab.About ? Visibility.Visible : Visibility.Collapsed;
        SettingsView.Visibility = tab == AppTab.Settings ? Visibility.Visible : Visibility.Collapsed;

        UpdateNavHighlight();

        if (tab == AppTab.Library)
            RefreshLibrary();
        else if (tab == AppTab.Settings)
            RefreshSettingsView();
    }

    private void DownloaderNavButton_Click(object sender, RoutedEventArgs e)
    {
        _selectedOtherSite = null;
        ApplySelectedSiteUI();
        SwitchTab(AppTab.Downloader);
    }

    private void LibraryNavButton_Click(object sender, RoutedEventArgs e)
    {
        SwitchTab(AppTab.Library);
    }

    private void InfoButton_Click(object sender, RoutedEventArgs e)
    {
        SwitchTab(AppTab.About);
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        SwitchTab(AppTab.Settings);
    }

    private void UpdateNavHighlight()
    {
        if (!_isInitialized)
            return;

        var accent = GetSystemAccentColor();
        var accentBrush = new SolidColorBrush(accent);
        var whiteBrush = new SolidColorBrush(Colors.White);
        var transparentBrush = new SolidColorBrush(Colors.Transparent);

        bool dlActive = _currentTab == AppTab.Downloader;
        DownloaderNavButton.Background = dlActive ? accentBrush : transparentBrush;
        if (dlActive)
        {
            DownloaderNavText.Foreground = whiteBrush;
            DownloaderNavIcon.Foreground = whiteBrush;
        }
        else
        {
            DownloaderNavText.ClearValue(TextBlock.ForegroundProperty);
            DownloaderNavIcon.Foreground = accentBrush;
        }

        bool libActive = _currentTab == AppTab.Library;
        LibraryNavButton.Background = libActive ? accentBrush : transparentBrush;
        if (libActive)
        {
            LibraryNavText.Foreground = whiteBrush;
            LibraryNavIcon.Foreground = whiteBrush;
        }
        else
        {
            LibraryNavText.ClearValue(TextBlock.ForegroundProperty);
            LibraryNavIcon.Foreground = accentBrush;
        }

        bool aboutActive = _currentTab == AppTab.About;
        if (aboutActive)
        {
            InfoButton.Background = accentBrush;
            InfoButtonIcon.Foreground = whiteBrush;
        }
        else
        {
            InfoButton.ClearValue(Control.BackgroundProperty);
            InfoButtonIcon.Foreground = accentBrush;
        }

        bool settingsActive = _currentTab == AppTab.Settings;
        if (settingsActive)
        {
            SettingsButton.Background = accentBrush;
            SettingsButtonIcon.Foreground = whiteBrush;
        }
        else
        {
            SettingsButton.ClearValue(Control.BackgroundProperty);
            SettingsButtonIcon.Foreground = accentBrush;
        }
    }

    private void RefreshSettingsView()
    {
        SettingsPathTextBox.Text = _downloadDirectory;
        SettingsEngineStatusText.Text = "Checking yt-dlp & FFmpeg status...";
        _ = Task.Run(async () =>
        {
            var ver = await _downloader.GetYtDlpVersionAsync();
            var hasFfmpeg = _downloader.FindExecutable("ffmpeg.exe") != null;
            DispatcherQueue.TryEnqueue(() =>
            {
                SettingsEngineStatusText.Text = $"yt-dlp: {ver}  •  FFmpeg: {(hasFfmpeg ? "ready" : "auto-install on first download")}";
            });
        });
    }

    private async void BrowseSettingsFolder_Click(object sender, RoutedEventArgs e)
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
            _downloadDirectory = folder.Path;
            Directory.CreateDirectory(_downloadDirectory);
            SettingsPathTextBox.Text = _downloadDirectory;
            SaveUserSettings();
        }
    }

    private async void SettingsUpdateYtDlp_Click(object sender, RoutedEventArgs e)
    {
        SettingsUpdateYtDlpBtn.IsEnabled = false;
        SettingsUpdateFfmpegBtn.IsEnabled = false;
        SettingsEngineStatusText.Text = "Downloading latest yt-dlp...";
        try
        {
            await _downloader.DownloadLatestYtDlpAsync();
            var ver = await _downloader.GetYtDlpVersionAsync();
            var hasFfmpeg = _downloader.FindExecutable("ffmpeg.exe") != null;
            SettingsEngineStatusText.Text = $"yt-dlp: {ver} (up to date)  •  FFmpeg: {(hasFfmpeg ? "ready" : "auto-install")}";
        }
        catch (Exception ex)
        {
            SettingsEngineStatusText.Text = $"yt-dlp update failed: {ex.Message}";
        }
        finally
        {
            SettingsUpdateYtDlpBtn.IsEnabled = true;
            SettingsUpdateFfmpegBtn.IsEnabled = true;
        }
    }

    private async void SettingsUpdateFfmpeg_Click(object sender, RoutedEventArgs e)
    {
        SettingsUpdateYtDlpBtn.IsEnabled = false;
        SettingsUpdateFfmpegBtn.IsEnabled = false;
        SettingsEngineStatusText.Text = "Downloading latest FFmpeg...";
        try
        {
            await _downloader.DownloadLatestFfmpegAsync();
            var ver = await _downloader.GetYtDlpVersionAsync();
            SettingsEngineStatusText.Text = $"yt-dlp: {ver}  •  FFmpeg: updated";
        }
        catch (Exception ex)
        {
            SettingsEngineStatusText.Text = $"FFmpeg update failed: {ex.Message}";
        }
        finally
        {
            SettingsUpdateYtDlpBtn.IsEnabled = true;
            SettingsUpdateFfmpegBtn.IsEnabled = true;
        }
    }

    private void OpenLinkedIn_Click(object sender, RoutedEventArgs e) =>
        OpenUrl("https://www.linkedin.com/in/iam-aryandas");

    private void OpenGitHubProfile_Click(object sender, RoutedEventArgs e) =>
        OpenUrl("https://github.com/aryandas079");

    private void OpenInstagram_Click(object sender, RoutedEventArgs e) =>
        OpenUrl("https://www.instagram.com/iam_aryandas");

    private void StarGitHubRepo_Click(object sender, RoutedEventArgs e) =>
        OpenUrl("https://github.com/aryandas079/youtube_video_download");

    private void OpenStorePublisher_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "ms-windows-store://publisher/?name=aryandas",
                UseShellExecute = true
            });
        }
        catch
        {
            OpenUrl("https://apps.microsoft.com/search?query=aryandas");
        }
    }

    private static void OpenUrl(string url)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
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
        bool playlistAsAudio = (PlaylistTypeComboBox?.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "audio";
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

    private void StyleModeTab(Button btn, bool active)
    {
        if (active)
        {
            btn.Background = new SolidColorBrush(GetSystemAccentColor());
            btn.Foreground = new SolidColorBrush(Colors.White);
            if (btn.Content is TextBlock tb)
                tb.Foreground = new SolidColorBrush(Colors.White);
        }
        else
        {
            btn.Background = new SolidColorBrush(Colors.Transparent);
            btn.ClearValue(Control.ForegroundProperty);
            if (btn.Content is TextBlock tb)
                tb.ClearValue(TextBlock.ForegroundProperty);
        }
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
            if (AudioFormatComboBox != null) AudioFormatComboBox.SelectedIndex = 0;
            if (AudioBitDepthComboBox != null) AudioBitDepthComboBox.SelectedIndex = 0;
            if (AudioSampleRateComboBox != null) AudioSampleRateComboBox.SelectedIndex = 2;
        }
        else
        {
            if (VideoFormatComboBox != null) VideoFormatComboBox.SelectedIndex = 0;
            if (VideoQualityComboBox != null) VideoQualityComboBox.SelectedIndex = 0;
        }

        UpdateCustomizerUI();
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
                    TextWrapping = TextWrapping.Wrap
                },
                PrimaryButtonText = "Keep Default",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Primary,
                RequestedTheme = RootGrid.RequestedTheme,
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
                TextWrapping = TextWrapping.Wrap
            },
            PrimaryButtonText = "Delete",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            RequestedTheme = RootGrid.RequestedTheme,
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
        var logText = $"Haze Media Downloader Log\nyt-dlp: {ver}\nOS: {Environment.OSVersion}\n\n{FullLogTextBox.Text}";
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
