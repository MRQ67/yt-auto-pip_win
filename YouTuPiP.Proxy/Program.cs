using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO.Pipes;

namespace YouTuPiP.Proxy
{
    class Program
    {
        private const string PipeName = "YouTuPiP_Communication";
        
        static async Task Main(string[] args)
        {
            try
            {
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] YouTuPiP Proxy started");
                
                // Read message from Chrome via stdin
                var message = await ReadMessageFromStdin();
                
                if (!string.IsNullOrEmpty(message))
                {
                    Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Received message from Chrome: {message.Length} bytes");
                    
                    // Forward message to Windows service via named pipe
                    var response = await ForwardMessageToService(message);
                    
                    Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Sending response to Chrome: {response.Length} bytes");
                    
                    // Send response back to Chrome via stdout
                    await SendResponseToChrome(response);
                }
                else
                {
                    Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] No message received from Chrome");
                    
                    // Send empty response
                    var emptyResponse = new
                    {
                        success = false,
                        error = "No message received from Chrome"
                    };
                    
                    await SendResponseToChrome(JsonSerializer.Serialize(emptyResponse));
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Proxy error: {ex.Message}");
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Stack trace: {ex.StackTrace}");
                
                // Send error response to Chrome
                var errorResponse = new
                {
                    success = false,
                    error = ex.Message,
                    errorType = ex.GetType().Name,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };
                
                await SendResponseToChrome(JsonSerializer.Serialize(errorResponse));
            }
        }
        
        private static async Task<string> ReadMessageFromStdin()
        {
            try
            {
                // Chrome sends messages with length prefix
                var lengthBytes = new byte[4];
                var bytesRead = await Console.OpenStandardInput().ReadAsync(lengthBytes, 0, 4);
                
                if (bytesRead != 4)
                {
                    Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Failed to read message length: expected 4 bytes, got {bytesRead}");
                    return null;
                }
                    
                var length = BitConverter.ToInt32(lengthBytes, 0);
                
                if (length <= 0)
                {
                    Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Invalid message length: {length}");
                    return null;
                }
                
                if (length > 1024 * 1024) // Max 1MB
                {
                    Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Message too large: {length} bytes (max 1MB)");
                    return null;
                }
                    
                var messageBytes = new byte[length];
                bytesRead = await Console.OpenStandardInput().ReadAsync(messageBytes, 0, length);
                
                if (bytesRead != length)
                {
                    Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Failed to read message content: expected {length} bytes, got {bytesRead}");
                    return null;
                }
                    
                var message = Encoding.UTF8.GetString(messageBytes);
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Successfully read message: {message.Length} characters");
                
                return message;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Error reading message from stdin: {ex.Message}");
                return null;
            }
        }
        
        private static async Task<string> ForwardMessageToService(string message)
        {
            try
            {
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Attempting to connect to YouTuPiP service...");
                
                using var pipeClient = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
                
                // Try to connect to the service (timeout after 5 seconds)
                await pipeClient.ConnectAsync(5000);
                
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Connected to YouTuPiP service successfully");
                
                // Send message to service
                var messageBytes = Encoding.UTF8.GetBytes(message);
                var lengthBytes = BitConverter.GetBytes(messageBytes.Length);
                
                await pipeClient.WriteAsync(lengthBytes, 0, lengthBytes.Length);
                await pipeClient.WriteAsync(messageBytes, 0, messageBytes.Length);
                await pipeClient.FlushAsync();
                
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Message sent to service: {messageBytes.Length} bytes");
                
                // Read response from service
                using var pipeClientIn = new NamedPipeClientStream(".", PipeName + "_Response", PipeDirection.In);
                await pipeClientIn.ConnectAsync(5000);
                
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Connected to response pipe");
                
                var responseLengthBytes = new byte[4];
                var bytesRead = await pipeClientIn.ReadAsync(responseLengthBytes, 0, 4);
                
                if (bytesRead != 4)
                {
                    Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Failed to read response length");
                    return JsonSerializer.Serialize(new
                    {
                        success = false,
                        error = "Failed to read response length from service"
                    });
                }
                
                var responseLength = BitConverter.ToInt32(responseLengthBytes, 0);
                
                if (responseLength <= 0 || responseLength > 1024 * 1024)
                {
                    Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Invalid response length: {responseLength}");
                    return JsonSerializer.Serialize(new
                    {
                        success = false,
                        error = $"Invalid response length from service: {responseLength}"
                    });
                }
                
                var responseBytes = new byte[responseLength];
                bytesRead = await pipeClientIn.ReadAsync(responseBytes, 0, responseLength);
                
                if (bytesRead != responseLength)
                {
                    Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Failed to read response content: expected {responseLength}, got {bytesRead}");
                    return JsonSerializer.Serialize(new
                    {
                        success = false,
                        error = "Failed to read complete response from service"
                    });
                }
                
                var response = Encoding.UTF8.GetString(responseBytes);
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Received response from service: {response.Length} characters");
                
                return response;
            }
            catch (TimeoutException)
            {
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Timeout connecting to YouTuPiP service");
                return JsonSerializer.Serialize(new
                {
                    success = false,
                    error = "YouTu PiP service is not running. Please start the application from the system tray.",
                    errorType = "ServiceNotRunning",
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Communication error: {ex.Message}");
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Exception type: {ex.GetType().Name}");
                
                return JsonSerializer.Serialize(new
                {
                    success = false,
                    error = $"Communication error: {ex.Message}",
                    errorType = ex.GetType().Name,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
        }
        
        private static async Task SendResponseToChrome(string response)
        {
            try
            {
                var responseBytes = Encoding.UTF8.GetBytes(response);
                var lengthBytes = BitConverter.GetBytes(responseBytes.Length);
                
                await Console.OpenStandardOutput().WriteAsync(lengthBytes, 0, lengthBytes.Length);
                await Console.OpenStandardOutput().WriteAsync(responseBytes, 0, responseBytes.Length);
                await Console.OpenStandardOutput().FlushAsync();
                
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Response sent to Chrome: {responseBytes.Length} bytes");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss}] Error sending response to Chrome: {ex.Message}");
                throw; // Re-throw to be caught by main try-catch
            }
        }
    }
}
