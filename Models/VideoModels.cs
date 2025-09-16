using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace YouTuPiP.Models
{
    public class VideoState : INotifyPropertyChanged
    {
        private double _currentTime;
        private bool _isPlaying;
        private double _volume;
        private double _playbackRate;

        public double CurrentTime
        {
            get => _currentTime;
            set => SetProperty(ref _currentTime, value);
        }

        public bool IsPlaying
        {
            get => _isPlaying;
            set => SetProperty(ref _isPlaying, value);
        }

        public double Volume
        {
            get => _volume;
            set => SetProperty(ref _volume, value);
        }

        public double PlaybackRate
        {
            get => _playbackRate;
            set => SetProperty(ref _playbackRate, value);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }

    public class VideoInfo
    {
        public string VideoUrl { get; set; }
        public string VideoTitle { get; set; }
        public int TabId { get; set; }
        public int WindowId { get; set; }
        public VideoState State { get; set; } = new VideoState();
    }

    public class PiPWindowInfo
    {
        public IntPtr WindowHandle { get; set; }
        public VideoInfo VideoInfo { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
    }
}
