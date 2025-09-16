using System;
using System.IO;
using System.Threading.Tasks;
using System.IO.Pipes;
using System.Text;
using Newtonsoft.Json;
using YouTuPiP.Models;

namespace YouTuPiP.Services
{
    public class NamedPipeService
    {
        private readonly string _pipeName;
        private NamedPipeServerStream _pipeServer;
        private bool _isListening;
        private readonly object _lockObject = new object();

        public event EventHandler<MessageBase> MessageReceived;
        public event EventHandler<string> ErrorOccurred;

        public NamedPipeService(string pipeName = "YouTuPiP_Communication")
        {
            _pipeName = pipeName;
        }

        public async Task StartListeningAsync()
        {
            if (_isListening) return;

            _isListening = true;
            await Task.Run(ListenForConnections);
        }

        public void StopListening()
        {
            _isListening = false;
            _pipeServer?.Dispose();
        }

        private async Task ListenForConnections()
        {
            while (_isListening)
            {
                try
                {
                    _pipeServer = new NamedPipeServerStream(
                        _pipeName,
                        PipeDirection.InOut,
                        1,
                        PipeTransmissionMode.Message,
                        PipeOptions.Asynchronous);

                    await _pipeServer.WaitForConnectionAsync();

                    if (_pipeServer.IsConnected)
                    {
                        await HandleClientConnection();
                    }
                }
                catch (Exception ex)
                {
                    ErrorOccurred?.Invoke(this, $"Pipe connection error: {ex.Message}");
                }
                finally
                {
                    _pipeServer?.Dispose();
                }
            }
        }

        private async Task HandleClientConnection()
        {
            try
            {
                var buffer = new byte[4096];
                var messageBuilder = new StringBuilder();

                while (_pipeServer.IsConnected && _isListening)
                {
                    var bytesRead = await _pipeServer.ReadAsync(buffer, 0, buffer.Length);
                    if (bytesRead == 0) break;

                    var message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    messageBuilder.Append(message);

                    // Check if we have a complete message
                    var fullMessage = messageBuilder.ToString();
                    if (fullMessage.Contains("}"))
                    {
                        await ProcessMessage(fullMessage);
                        messageBuilder.Clear();
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, $"Message handling error: {ex.Message}");
            }
        }

        private async Task ProcessMessage(string messageJson)
        {
            try
            {
                var message = JsonConvert.DeserializeObject<MessageBase>(messageJson);
                if (message != null)
                {
                    MessageReceived?.Invoke(this, message);
                }
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, $"Message parsing error: {ex.Message}");
            }
        }

        public async Task SendMessageAsync(MessageBase message)
        {
            try
            {
                if (_pipeServer?.IsConnected == true)
                {
                    var json = JsonConvert.SerializeObject(message);
                    var bytes = Encoding.UTF8.GetBytes(json);
                    await _pipeServer.WriteAsync(bytes, 0, bytes.Length);
                    await _pipeServer.FlushAsync();
                }
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, $"Send message error: {ex.Message}");
            }
        }

        public async Task SendToExtensionAsync(MessageBase message)
        {
            try
            {
                using var client = new NamedPipeClientStream(".", _pipeName, PipeDirection.Out);
                await client.ConnectAsync(5000);
                
                var json = JsonConvert.SerializeObject(message);
                var bytes = Encoding.UTF8.GetBytes(json);
                await client.WriteAsync(bytes, 0, bytes.Length);
                await client.FlushAsync();
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, $"Send to extension error: {ex.Message}");
            }
        }
    }
}
