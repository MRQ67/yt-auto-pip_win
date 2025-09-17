using System;
using System.IO;
using System.Windows;
using System.Text.Json;
using YouTuPiP.Models;

namespace YouTuPiP.Services
{
    public class ConfigurationService
    {
        private readonly string _configPath;
        private AppConfiguration _config;

        public ConfigurationService()
        {
            _configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
            LoadConfiguration();
        }

        public AppConfiguration Config => _config;

        private void LoadConfiguration()
        {
            try
            {
                if (File.Exists(_configPath))
                {
                    var json = File.ReadAllText(_configPath);
                    _config = JsonSerializer.Deserialize<AppConfiguration>(json) ?? new AppConfiguration();
                }
                else
                {
                    _config = new AppConfiguration();
                    SaveConfiguration();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading configuration: {ex.Message}", "Configuration Error", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                _config = new AppConfiguration();
            }
        }

        public void SaveConfiguration()
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                var json = JsonSerializer.Serialize(_config, options);
                File.WriteAllText(_configPath, json);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving configuration: {ex.Message}", "Configuration Error", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    public class AppConfiguration
    {
        public WindowConfig Window { get; set; } = new WindowConfig();
        public VideoConfig Video { get; set; } = new VideoConfig();
        public CommunicationConfig Communication { get; set; } = new CommunicationConfig();
        public SystemConfig System { get; set; } = new SystemConfig();
        public UiConfig Ui { get; set; } = new UiConfig();
    }

    public class WindowConfig
    {
        public int DefaultWidth { get; set; } = 640;
        public int DefaultHeight { get; set; } = 360;
        public string DefaultPosition { get; set; } = "top-right";
        public bool AlwaysOnTop { get; set; } = true;
        public bool RememberPosition { get; set; } = true;
        public bool RememberSize { get; set; } = true;
        public int MinWidth { get; set; } = 320;
        public int MinHeight { get; set; } = 180;
        public int MaxWidth { get; set; } = 1920;
        public int MaxHeight { get; set; } = 1080;
    }

    public class VideoConfig
    {
        public int UpdateInterval { get; set; } = 100;
        public string Quality { get; set; } = "auto";
        public bool Autoplay { get; set; } = true;
        public bool Mute { get; set; } = false;
    }

    public class CommunicationConfig
    {
        public string PipeName { get; set; } = "YouTuPiP_Communication";
        public int Timeout { get; set; } = 5000;
        public int RetryAttempts { get; set; } = 3;
    }

    public class SystemConfig
    {
        public bool MinimizeToTray { get; set; } = true;
        public bool StartWithWindows { get; set; } = false;
        public bool CheckForUpdates { get; set; } = true;
    }

    public class UiConfig
    {
        public string BorderColor { get; set; } = "#ff0000";
        public int BorderWidth { get; set; } = 2;
        public int BorderRadius { get; set; } = 8;
        public string BackgroundColor { get; set; } = "#000000";
        public int ControlBarHeight { get; set; } = 40;
    }
}
