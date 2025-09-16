using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace YouTuPiP.Models
{
    public class MessageBase
    {
        [JsonProperty("action")]
        public string Action { get; set; }
    }

    // Incoming messages from Chrome extension
    public class CreatePiPMessage : MessageBase
    {
        [JsonProperty("videoUrl")]
        public string VideoUrl { get; set; }

        [JsonProperty("videoTitle")]
        public string VideoTitle { get; set; }

        [JsonProperty("currentTime")]
        public double CurrentTime { get; set; }

        [JsonProperty("isPlaying")]
        public bool IsPlaying { get; set; }

        [JsonProperty("volume")]
        public double Volume { get; set; }

        [JsonProperty("playbackRate")]
        public double PlaybackRate { get; set; }

        [JsonProperty("tabId")]
        public int TabId { get; set; }

        [JsonProperty("windowId")]
        public int WindowId { get; set; }
    }

    public class UpdateStateMessage : MessageBase
    {
        [JsonProperty("currentTime")]
        public double CurrentTime { get; set; }

        [JsonProperty("isPlaying")]
        public bool IsPlaying { get; set; }

        [JsonProperty("volume")]
        public double Volume { get; set; }

        [JsonProperty("playbackRate")]
        public double PlaybackRate { get; set; }
    }

    public class ClosePiPMessage : MessageBase
    {
        [JsonProperty("reason")]
        public string Reason { get; set; }
    }

    // Outgoing messages to Chrome extension
    public class PiPCreatedMessage : MessageBase
    {
        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("windowHandle")]
        public long WindowHandle { get; set; }

        [JsonProperty("error")]
        public string Error { get; set; }
    }

    public class PiPClosedMessage : MessageBase
    {
        [JsonProperty("reason")]
        public string Reason { get; set; }

        [JsonProperty("finalTime")]
        public double FinalTime { get; set; }

        [JsonProperty("wasPlaying")]
        public bool WasPlaying { get; set; }
    }

    public class StateChangeMessage : MessageBase
    {
        [JsonProperty("currentTime")]
        public double CurrentTime { get; set; }

        [JsonProperty("isPlaying")]
        public bool IsPlaying { get; set; }

        [JsonProperty("volume")]
        public double Volume { get; set; }

        [JsonProperty("playbackRate")]
        public double PlaybackRate { get; set; }
    }

    public class ErrorMessage : MessageBase
    {
        [JsonProperty("errorType")]
        public string ErrorType { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; }

        [JsonProperty("code")]
        public string Code { get; set; }
    }
}
