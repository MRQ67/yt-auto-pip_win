using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Forms;
using YouTuPiP.Models;
using YouTuPiP.Services;
using YouTuPiP.Windows;
using Application = System.Windows.Application;

namespace YouTuPiP
{
    public partial class App : Application
    {
        private ConfigurationService _configService;
        private NamedPipeService _pipeService;
        private List<PiPWindow> _activeWindows;
        private NotifyIcon _trayIcon;
        private bool _isShuttingDown;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Initialize services
            _configService = new ConfigurationService();
            _pipeService = new NamedPipeService(_configService.Config.Communication.PipeName);
            _activeWindows = new List<PiPWindow>();

            // Setup system tray
            SetupSystemTray();

            // Start listening for messages
            _pipeService.MessageReceived += OnMessageReceived;
            _pipeService.ErrorOccurred += OnErrorOccurred;

            _pipeService.StartListeningAsync();

            // Hide main window (we only show PiP windows)
            MainWindow = new Window { Visibility = Visibility.Hidden };
            MainWindow.Show();
        }

        private void SetupSystemTray()
        {
            try
            {
                _trayIcon = new NotifyIcon();
                _trayIcon.Icon = System.Drawing.SystemIcons.Application;
                _trayIcon.Text = "YouTu PiP Player";
                _trayIcon.Visible = true;

                // Create context menu
                var contextMenu = new ContextMenuStrip();
                contextMenu.Items.Add("Show PiP Window", null, OnShowPiPWindow);
                contextMenu.Items.Add("Hide PiP Window", null, OnHidePiPWindow);
                contextMenu.Items.Add("-");
                contextMenu.Items.Add("Settings", null, OnShowSettings);
                contextMenu.Items.Add("-");
                contextMenu.Items.Add("Exit", null, OnExit);

                _trayIcon.ContextMenuStrip = contextMenu;
                _trayIcon.DoubleClick += OnTrayIconDoubleClick;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error setting up system tray: {ex.Message}", "System Tray Error", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnMessageReceived(object sender, MessageBase message)
        {
            Dispatcher.Invoke(() =>
            {
                try
                {
                    switch (message.Action)
                    {
                        case "create_pip":
                            HandleCreatePiP(message as CreatePiPMessage);
                            break;
                        case "update_state":
                            HandleUpdateState(message as UpdateStateMessage);
                            break;
                        case "close_pip":
                            HandleClosePiP(message as ClosePiPMessage);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error handling message: {ex.Message}", "Message Error", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            });
        }

        private void HandleCreatePiP(CreatePiPMessage message)
        {
            try
            {
                var videoInfo = new VideoInfo
                {
                    VideoUrl = message.VideoUrl,
                    VideoTitle = message.VideoTitle,
                    TabId = message.TabId,
                    WindowId = message.WindowId,
                    State = new VideoState
                    {
                        CurrentTime = message.CurrentTime,
                        IsPlaying = message.IsPlaying,
                        Volume = message.Volume,
                        PlaybackRate = message.PlaybackRate
                    }
                };

                var pipWindow = new PiPWindow(videoInfo, _configService, _pipeService);
                _activeWindows.Add(pipWindow);

                pipWindow.Show();

                // Send success response
                var response = new PiPCreatedMessage
                {
                    Action = "pip_created",
                    Success = true,
                    WindowHandle = pipWindow.GetHashCode(),
                    Error = null
                };

                _pipeService.SendToExtensionAsync(response);
            }
            catch (Exception ex)
            {
                // Send error response
                var response = new PiPCreatedMessage
                {
                    Action = "pip_created",
                    Success = false,
                    WindowHandle = 0,
                    Error = ex.Message
                };

                _pipeService.SendToExtensionAsync(response);
            }
        }

        private void HandleUpdateState(UpdateStateMessage message)
        {
            // Update all active windows with new state
            foreach (var window in _activeWindows)
            {
                if (window.IsActive)
                {
                    window.UpdateVideoState(message);
                }
            }
        }

        private void HandleClosePiP(ClosePiPMessage message)
        {
            // Close all active windows
            foreach (var window in _activeWindows.ToArray())
            {
                window.Close();
            }
            _activeWindows.Clear();
        }

        private void OnErrorOccurred(object sender, string error)
        {
            Dispatcher.Invoke(() =>
            {
                System.Diagnostics.Debug.WriteLine($"Pipe Service Error: {error}");
            });
        }

        private void OnShowPiPWindow(object sender, EventArgs e)
        {
            // Show all active windows
            foreach (var window in _activeWindows)
            {
                window.Show();
                window.Activate();
            }
        }

        private void OnHidePiPWindow(object sender, EventArgs e)
        {
            // Hide all active windows
            foreach (var window in _activeWindows)
            {
                window.Hide();
            }
        }

        private void OnShowSettings(object sender, EventArgs e)
        {
            MessageBox.Show("Settings functionality will be implemented in a future version.", 
                "Settings", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnExit(object sender, EventArgs e)
        {
            _isShuttingDown = true;
            Shutdown();
        }

        private void OnTrayIconDoubleClick(object sender, EventArgs e)
        {
            OnShowPiPWindow(sender, e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (!_isShuttingDown)
            {
                _isShuttingDown = true;
            }

            // Clean up resources
            _pipeService?.StopListening();
            _trayIcon?.Dispose();

            base.OnExit(e);
        }
    }
}
