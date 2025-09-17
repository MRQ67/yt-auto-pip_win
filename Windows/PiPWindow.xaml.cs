using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using YouTuPiP.Models;
using YouTuPiP.Services;

namespace YouTuPiP.Windows
{
    public partial class PiPWindow : Window
    {
        private readonly VideoInfo _videoInfo;
        private readonly ConfigurationService _configService;
        private readonly NamedPipeService _pipeService;
        private WebView2 _webView;
        private bool _isClosing;

        public PiPWindow(VideoInfo videoInfo, ConfigurationService configService, NamedPipeService pipeService)
        {
            _videoInfo = videoInfo;
            _configService = configService;
            _pipeService = pipeService;
            
            InitializeComponent();
            SetupWindow();
            SetupWebView();
            SetupControls();
        }

        private void SetupWindow()
        {
            var config = _configService.Config;
            
            // Window properties
            Title = $"YouTu PiP - {_videoInfo.VideoTitle}";
            Width = config.Window.DefaultWidth;
            Height = config.Window.DefaultHeight;
            MinWidth = config.Window.MinWidth;
            MinHeight = config.Window.MinHeight;
            MaxWidth = config.Window.MaxWidth;
            MaxHeight = config.Window.MaxHeight;
            Topmost = config.Window.AlwaysOnTop;
            ResizeMode = ResizeMode.CanResize;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;

            // Position window
            PositionWindow();

            // Create custom border
            CreateCustomBorder();
        }

        private void PositionWindow()
        {
            var screenWidth = SystemParameters.PrimaryScreenWidth;
            var screenHeight = SystemParameters.PrimaryScreenHeight;
            
            // Position at top-right corner with 20px margin
            Left = screenWidth - Width - 20;
            Top = 20;
        }

        private void CreateCustomBorder()
        {
            var config = _configService.Config.Ui;
            
            // Create main border
            var mainBorder = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(config.BackgroundColor)),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(config.BorderColor)),
                BorderThickness = new Thickness(config.BorderWidth),
                CornerRadius = new CornerRadius(config.BorderRadius)
            };

            // Add drop shadow effect
            mainBorder.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = Colors.Black,
                Direction = 315,
                ShadowDepth = 5,
                Opacity = 0.3,
                BlurRadius = 10
            };

            Content = mainBorder;
        }

        private async void SetupWebView()
        {
            try
            {
                _webView = new WebView2();
                _webView.NavigationCompleted += OnNavigationCompleted;
                _webView.CoreWebView2InitializationCompleted += OnCoreWebView2InitializationCompleted;

                // Add WebView to main border
                if (Content is Border mainBorder)
                {
                    mainBorder.Child = _webView;
                }

                await _webView.EnsureCoreWebView2Async();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error initializing WebView2: {ex.Message}", "WebView2 Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnCoreWebView2InitializationCompleted(object sender, CoreWebView2InitializationCompletedEventArgs e)
        {
            if (e.IsSuccess)
            {
                var coreWebView2 = _webView.CoreWebView2;
                
                // Configure WebView2 settings for performance
                coreWebView2.Settings.IsStatusBarEnabled = false;
                coreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                coreWebView2.Settings.AreDevToolsEnabled = false;
                coreWebView2.Settings.IsZoomControlEnabled = false;
                coreWebView2.Settings.AreHostObjectsAllowed = false;
                coreWebView2.Settings.IsScriptEnabled = true;
                coreWebView2.Settings.IsWebMessageEnabled = true;
                
                // Performance optimizations
                coreWebView2.Settings.IsPasswordAutosaveEnabled = false;
                coreWebView2.Settings.IsGeneralAutofillEnabled = false;
                coreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;
                coreWebView2.Settings.IsSwipeNavigationEnabled = false;
                coreWebView2.Settings.IsPinchZoomEnabled = false;
                coreWebView2.Settings.IsBuiltInErrorPageEnabled = false;

                // Load the video
                LoadVideo();
            }
        }

        private void LoadVideo()
        {
            try
            {
                var videoUrl = _videoInfo.VideoUrl;
                _webView.CoreWebView2.Navigate(videoUrl);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading video: {ex.Message}", "Video Load Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnNavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (e.IsSuccess)
            {
                InjectCustomControls();
                SyncVideoState();
            }
        }

        private async void InjectCustomControls()
        {
            try
            {
                var script = @"
                    // Hide YouTube's native controls
                    const style = document.createElement('style');
                    style.textContent = `
                        .ytp-chrome-top, .ytp-chrome-bottom, .ytp-progress-bar-container,
                        .ytp-title, .ytp-show-cards-title, .ytp-impression-link {
                            display: none !important;
                        }
                        .html5-video-player {
                            cursor: none !important;
                        }
                    `;
                    document.head.appendChild(style);

                    // Throttle timeupdate events to reduce CPU usage
                    let lastTimeUpdate = 0;
                    const THROTTLE_INTERVAL = 1000; // Update every 1 second instead of every frame

                    // Listen for video events
                    const video = document.querySelector('video');
                    if (video) {
                        video.addEventListener('timeupdate', () => {
                            const now = Date.now();
                            if (now - lastTimeUpdate >= THROTTLE_INTERVAL) {
                                lastTimeUpdate = now;
                                window.chrome.webview.postMessage({
                                    type: 'timeupdate',
                                    currentTime: video.currentTime,
                                    isPlaying: !video.paused,
                                    volume: video.volume,
                                    playbackRate: video.playbackRate
                                });
                            }
                        });

                        video.addEventListener('play', () => {
                            window.chrome.webview.postMessage({
                                type: 'play'
                            });
                        });

                        video.addEventListener('pause', () => {
                            window.chrome.webview.postMessage({
                                type: 'pause'
                            });
                        });
                    }
                ";

                await _webView.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(script);
            }
            catch (Exception ex)
            {
                // Log error but don't show to user
                System.Diagnostics.Debug.WriteLine($"Error injecting controls: {ex.Message}");
            }
        }

        private void SyncVideoState()
        {
            try
            {
                var state = _videoInfo.State;
                var script = $@"
                    const video = document.querySelector('video');
                    if (video) {{
                        video.currentTime = {state.CurrentTime};
                        video.volume = {state.Volume};
                        video.playbackRate = {state.PlaybackRate};
                        {(state.IsPlaying ? "video.play();" : "video.pause();")}
                    }}
                ";

                _webView.CoreWebView2.PostWebMessageAsString(script);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error syncing video state: {ex.Message}");
            }
        }

        private void SetupControls()
        {
            var config = _configService.Config.Ui;
            
            // Create control bar
            var controlBar = new Grid
            {
                Height = config.ControlBarHeight,
                Background = new SolidColorBrush(Color.FromArgb(200, 0, 0, 0))
            };

            // Add control buttons
            var playPauseButton = CreateControlButton("▶️", TogglePlayPause);
            var closeButton = CreateControlButton("❌", ClosePiP);
            var returnButton = CreateControlButton("📱", ReturnToTab);

            // Position buttons
            Grid.SetColumn(playPauseButton, 0);
            Grid.SetColumn(closeButton, 1);
            Grid.SetColumn(returnButton, 2);

            controlBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            controlBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            controlBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            controlBar.Children.Add(playPauseButton);
            controlBar.Children.Add(closeButton);
            controlBar.Children.Add(returnButton);

            // Add control bar to window
            if (Content is Border mainBorder)
            {
                var stackPanel = new StackPanel();
                stackPanel.Children.Add(_webView);
                stackPanel.Children.Add(controlBar);
                mainBorder.Child = stackPanel;
            }
        }

        private Button CreateControlButton(string content, RoutedEventHandler clickHandler)
        {
            var button = new Button
            {
                Content = content,
                FontSize = 16,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Brushes.White,
                Margin = new Thickness(5)
            };

            button.Click += clickHandler;
            return button;
        }

        private async void TogglePlayPause(object sender, RoutedEventArgs e)
        {
            try
            {
                var script = @"
                    const video = document.querySelector('video');
                    if (video) {
                        if (video.paused) {
                            video.play();
                        } else {
                            video.pause();
                        }
                    }
                ";

                await _webView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error toggling play/pause: {ex.Message}");
            }
        }

        private void ClosePiP(object sender, RoutedEventArgs e)
        {
            CloseWindow("user_close");
        }

        private void ReturnToTab(object sender, RoutedEventArgs e)
        {
            CloseWindow("user_return_to_tab");
        }

        private void CloseWindow(string reason)
        {
            if (_isClosing) return;
            _isClosing = true;

            // Send close message to extension
            var closeMessage = new PiPClosedMessage
            {
                Action = "pip_closed",
                Reason = reason,
                FinalTime = _videoInfo.State.CurrentTime,
                WasPlaying = _videoInfo.State.IsPlaying
            };

            _ = _pipeService.SendToExtensionAsync(closeMessage);

            Close();
        }

        public void UpdateVideoState(UpdateStateMessage message)
        {
            try
            {
                _videoInfo.State.CurrentTime = message.CurrentTime;
                _videoInfo.State.IsPlaying = message.IsPlaying;
                _videoInfo.State.Volume = message.Volume;
                _videoInfo.State.PlaybackRate = message.PlaybackRate;

                SyncVideoState();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating video state: {ex.Message}");
            }
        }

        public new bool IsActive => IsVisible && !_isClosing;

        protected override void OnClosed(EventArgs e)
        {
            _webView?.Dispose();
            base.OnClosed(e);
        }
    }
}
