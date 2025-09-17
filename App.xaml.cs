using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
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
        private static Mutex _mutex;
        private ConfigurationService _configService;
        private NamedPipeService _pipeService;
        private ProxyCommunicationService _proxyService;
        private List<PiPWindow> _activeWindows;
        private NotifyIcon _trayIcon;
        private bool _isShuttingDown;

        protected override void OnStartup(StartupEventArgs e)
        {
            // Check for single instance
            const string mutexName = "YouTuPiP_SingleInstance";
            _mutex = new Mutex(true, mutexName, out bool isNewInstance);
            
            if (!isNewInstance)
            {
                // Another instance is already running
                System.Windows.MessageBox.Show("YouTu PiP is already running. Check the system tray.", 
                    "Already Running", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                Shutdown();
                return;
            }

            base.OnStartup(e);

            // Initialize services
            _configService = new ConfigurationService();
            _pipeService = new NamedPipeService(_configService.Config.Communication.PipeName);
            _proxyService = new ProxyCommunicationService("YouTuPiP_Communication");
            _activeWindows = new List<PiPWindow>();

            // Setup system tray
            SetupSystemTray();

            // Start listening for messages from both services
            _pipeService.MessageReceived += OnMessageReceived;
            _pipeService.ErrorOccurred += OnErrorOccurred;
            _proxyService.MessageReceived += OnMessageReceived;
            _proxyService.ErrorOccurred += OnErrorOccurred;

            _ = _pipeService.StartListeningAsync();
            _ = _proxyService.StartListeningAsync();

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
                System.Windows.MessageBox.Show($"Error setting up system tray: {ex.Message}", "System Tray Error", 
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            }
        }

        private void OnMessageReceived(object sender, MessageBase message)
        {
            Dispatcher.Invoke(() =>
            {
                try
                {
                    if (message == null)
                    {
                        System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Received null message");
                        return;
                    }
                    
                    System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Message received: {message.Action}");
                    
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
                        case "heartbeat":
                            HandleHeartbeat(message as HeartbeatMessage);
                            break;
                        default:
                            System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Unknown message action: {message.Action}");
                            // Send error response for unknown actions
                            var errorResponse = new ErrorMessage
                            {
                                Action = "error",
                                ErrorType = "UnknownAction",
                                Message = $"Unknown message action: {message.Action}",
                                Code = "UNKNOWN_ACTION"
                            };
                            _ = _pipeService.SendToExtensionAsync(errorResponse);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Error handling message: {ex.Message}");
                    System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Stack trace: {ex.StackTrace}");
                    
                    // Send error response to extension
                    try
                    {
                        var errorResponse = new ErrorMessage
                        {
                            Action = "error",
                            ErrorType = ex.GetType().Name,
                            Message = ex.Message,
                            Code = "MESSAGE_HANDLING_ERROR"
                        };
                        _ = _pipeService.SendToExtensionAsync(errorResponse);
                    }
                    catch (Exception responseEx)
                    {
                        System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Failed to send error response: {responseEx.Message}");
                    }
                    
                    // Show user-friendly error message
                    System.Windows.MessageBox.Show($"Error handling message: {ex.Message}", "Message Error", 
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                }
            });
        }

        private void HandleCreatePiP(CreatePiPMessage message)
        {
            try
            {
                if (message == null)
                {
                    System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] HandleCreatePiP called with null message");
                    SendErrorResponse("pip_created", "Null message received", "NULL_MESSAGE");
                    return;
                }
                
                System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] HandleCreatePiP called: {message.VideoUrl}");
                
                // Validate required fields
                if (string.IsNullOrEmpty(message.VideoUrl))
                {
                    System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Missing video URL");
                    SendErrorResponse("pip_created", "Missing video URL", "MISSING_VIDEO_URL");
                    return;
                }
                
                if (string.IsNullOrEmpty(message.VideoTitle))
                {
                    System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Missing video title");
                    message.VideoTitle = "Unknown Video"; // Provide default
                }
                
                var videoInfo = new VideoInfo
                {
                    VideoUrl = message.VideoUrl,
                    VideoTitle = message.VideoTitle,
                    TabId = message.TabId,
                    WindowId = message.WindowId,
                    State = new VideoState
                    {
                        CurrentTime = Math.Max(0, message.CurrentTime),
                        IsPlaying = message.IsPlaying,
                        Volume = Math.Max(0, Math.Min(1, message.Volume)),
                        PlaybackRate = Math.Max(0.25, Math.Min(4, message.PlaybackRate))
                    }
                };

                System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Creating PiP window for: {videoInfo.VideoTitle}");
                
                var pipWindow = new PiPWindow(videoInfo, _configService, _pipeService);
                _activeWindows.Add(pipWindow);

                System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] PiP window created, showing...");
                pipWindow.Show();
                pipWindow.Activate();

                System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] PiP window shown successfully");

                // Send success response
                var response = new PiPCreatedMessage
                {
                    Action = "pip_created",
                    Success = true,
                    WindowHandle = pipWindow.GetHashCode(),
                    Error = null
                };

                _ = _pipeService.SendToExtensionAsync(response);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Error in HandleCreatePiP: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Stack trace: {ex.StackTrace}");
                
                // Send error response
                SendErrorResponse("pip_created", ex.Message, ex.GetType().Name);
            }
        }
        
        private void SendErrorResponse(string action, string errorMessage, string errorCode)
        {
            try
            {
                var response = new PiPCreatedMessage
                {
                    Action = action,
                    Success = false,
                    WindowHandle = 0,
                    Error = errorMessage
                };

                _ = _pipeService.SendToExtensionAsync(response);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Failed to send error response: {ex.Message}");
            }
        }

        private void HandleHeartbeat(HeartbeatMessage message)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Received heartbeat from extension");
                
                // Send heartbeat response back
                var response = new MessageBase
                {
                    Action = "heartbeat"
                };
                
                _ = _pipeService.SendToExtensionAsync(response);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Error handling heartbeat: {ex.Message}");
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
            System.Windows.MessageBox.Show("Settings functionality will be implemented in a future version.", 
                "Settings", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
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
            _proxyService?.StopListening();
            _trayIcon?.Dispose();
            _mutex?.ReleaseMutex();
            _mutex?.Dispose();

            base.OnExit(e);
        }
    }
}
