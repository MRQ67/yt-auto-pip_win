using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace YouTuPiP.Models
{
    public class MessageBase
    {
        [JsonPropertyName("action")]
        public string Action { get; set; }
    }

    // Incoming messages from Chrome extension
    public class CreatePiPMessage : MessageBase
    {
        [JsonPropertyName("videoUrl")]
        public string VideoUrl { get; set; }

        [JsonPropertyName("videoTitle")]
        public string VideoTitle { get; set; }

        [JsonPropertyName("currentTime")]
        public double CurrentTime { get; set; }

        [JsonPropertyName("isPlaying")]
        public bool IsPlaying { get; set; }

        [JsonPropertyName("volume")]
        public double Volume { get; set; }

        [JsonPropertyName("playbackRate")]
        public double PlaybackRate { get; set; }

        [JsonPropertyName("tabId")]
        public int TabId { get; set; }

        [JsonPropertyName("windowId")]
        public int WindowId { get; set; }
    }

    public class UpdateStateMessage : MessageBase
    {
        [JsonPropertyName("currentTime")]
        public double CurrentTime { get; set; }

        [JsonPropertyName("isPlaying")]
        public bool IsPlaying { get; set; }

        [JsonPropertyName("volume")]
        public double Volume { get; set; }

        [JsonPropertyName("playbackRate")]
        public double PlaybackRate { get; set; }
    }

    public class ClosePiPMessage : MessageBase
    {
        [JsonPropertyName("reason")]
        public string Reason { get; set; }
    }

    public class HeartbeatMessage : MessageBase
    {
        [JsonPropertyName("timestamp")]
        public long Timestamp { get; set; }
    }

    // Outgoing messages to Chrome extension
    public class PiPCreatedMessage : MessageBase
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("windowHandle")]
        public long WindowHandle { get; set; }

        [JsonPropertyName("error")]
        public string Error { get; set; }
    }

    public class PiPClosedMessage : MessageBase
    {
        [JsonPropertyName("reason")]
        public string Reason { get; set; }

        [JsonPropertyName("finalTime")]
        public double FinalTime { get; set; }

        [JsonPropertyName("wasPlaying")]
        public bool WasPlaying { get; set; }
    }

    public class StateChangeMessage : MessageBase
    {
        [JsonPropertyName("currentTime")]
        public double CurrentTime { get; set; }

        [JsonPropertyName("isPlaying")]
        public bool IsPlaying { get; set; }

        [JsonPropertyName("volume")]
        public double Volume { get; set; }

        [JsonPropertyName("playbackRate")]
        public double PlaybackRate { get; set; }
    }

    public class ErrorMessage : MessageBase
    {
        [JsonPropertyName("errorType")]
        public string ErrorType { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; }

        [JsonPropertyName("code")]
        public string Code { get; set; }
    }
}
