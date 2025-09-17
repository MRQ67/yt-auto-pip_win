using System;
using System.IO;
using System.Threading.Tasks;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using YouTuPiP.Models;

namespace YouTuPiP.Services
{
    public class ProxyCommunicationService
    {
        private readonly string _pipeName;
        private NamedPipeServerStream _pipeServer;
        private NamedPipeServerStream _responseServer;
        private bool _isListening;
        private readonly object _lockObject = new object();

        public event EventHandler<MessageBase> MessageReceived;
        public event EventHandler<string> ErrorOccurred;

        public ProxyCommunicationService(string pipeName = "YouTuPiP_Communication")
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
            _responseServer?.Dispose();
        }

        private async Task ListenForConnections()
        {
            while (_isListening)
            {
                try
                {
                    // Create servers for bidirectional communication
                    _pipeServer = new NamedPipeServerStream(
                        _pipeName,
                        PipeDirection.In,
                        1,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous);

                    _responseServer = new NamedPipeServerStream(
                        _pipeName + "_Response",
                        PipeDirection.Out,
                        1,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous);

                    // Wait for both connections
                    await Task.WhenAll(
                        _pipeServer.WaitForConnectionAsync(),
                        _responseServer.WaitForConnectionAsync()
                    );

                    if (_pipeServer.IsConnected && _responseServer.IsConnected)
                    {
                        await HandleProxyConnection();
                    }
                }
                catch (Exception ex)
                {
                    ErrorOccurred?.Invoke(this, $"Proxy connection error: {ex.Message}");
                }
                finally
                {
                    _pipeServer?.Dispose();
                    _responseServer?.Dispose();
                }
            }
        }

        private async Task HandleProxyConnection()
        {
            try
            {
                // Read message length
                var lengthBytes = new byte[4];
                var bytesRead = await _pipeServer.ReadAsync(lengthBytes, 0, 4);
                
                if (bytesRead != 4) return;
                
                var length = BitConverter.ToInt32(lengthBytes, 0);
                
                if (length <= 0 || length > 1024 * 1024) return; // Max 1MB
                
                // Read message content
                var messageBytes = new byte[length];
                bytesRead = await _pipeServer.ReadAsync(messageBytes, 0, length);
                
                if (bytesRead != length) return;
                
                var messageJson = Encoding.UTF8.GetString(messageBytes);
                
                // Process the message
                var response = await ProcessMessage(messageJson);
                
                // Send response back
                await SendResponse(response);
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, $"Proxy message handling error: {ex.Message}");
                
                // Send error response
                var errorResponse = new
                {
                    success = false,
                    error = ex.Message
                };
                
                await SendResponse(JsonSerializer.Serialize(errorResponse));
            }
        }

        private async Task<string> ProcessMessage(string messageJson)
        {
            try
            {
                if (string.IsNullOrEmpty(messageJson))
                {
                    return JsonSerializer.Serialize(new
                    {
                        success = false,
                        error = "Empty message received",
                        errorType = "EmptyMessage",
                        timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    });
                }

                System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Processing message: {messageJson.Length} characters");
                
                var message = JsonSerializer.Deserialize<MessageBase>(messageJson);
                if (message != null && !string.IsNullOrEmpty(message.Action))
                {
                    System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Message action: {message.Action}");
                    
                    // Trigger the message received event
                    MessageReceived?.Invoke(this, message);
                    
                    // Return success response
                    return JsonSerializer.Serialize(new
                    {
                        success = true,
                        message = "Message processed successfully",
                        action = message.Action,
                        timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    });
                }
                
                return JsonSerializer.Serialize(new
                {
                    success = false,
                    error = "Invalid message format or missing action",
                    errorType = "InvalidMessage",
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (JsonException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] JSON parsing error: {ex.Message}");
                return JsonSerializer.Serialize(new
                {
                    success = false,
                    error = $"JSON parsing error: {ex.Message}",
                    errorType = "JsonParseError",
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] Message processing error: {ex.Message}");
                return JsonSerializer.Serialize(new
                {
                    success = false,
                    error = $"Message processing error: {ex.Message}",
                    errorType = ex.GetType().Name,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
        }

        private async Task SendResponse(string response)
        {
            try
            {
                var responseBytes = Encoding.UTF8.GetBytes(response);
                var lengthBytes = BitConverter.GetBytes(responseBytes.Length);
                
                await _responseServer.WriteAsync(lengthBytes, 0, lengthBytes.Length);
                await _responseServer.WriteAsync(responseBytes, 0, responseBytes.Length);
                await _responseServer.FlushAsync();
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, $"Response sending error: {ex.Message}");
            }
        }
    }
}
