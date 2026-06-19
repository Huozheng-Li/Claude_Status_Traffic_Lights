using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Windows.Threading;
using ClaudeStatusTrafficLights.Models;
using ClaudeStatusTrafficLights.ViewModels;

namespace ClaudeStatusTrafficLights.Services;

public class HookService
{
    private readonly StatusViewModel _viewModel;
    private HttpListener? _listener;
    private CancellationTokenSource? _cts;
    private System.Threading.Timer? _idleTimer;
    private string _lastSessionId = "default";

    public int Port { get; } = 18080;

    public HookService(StatusViewModel viewModel)
    {
        _viewModel = viewModel;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://localhost:{Port}/");
        _listener.Start();

        Task.Run(() => ListenLoop(_cts.Token));
    }

    public void Stop()
    {
        _cts?.Cancel();
        _idleTimer?.Dispose();
        _listener?.Stop();
        _listener?.Close();
    }

    private void RestartIdleTimer()
    {
        _idleTimer?.Dispose();
        var session = _viewModel.ActiveSessions.FirstOrDefault(s => s.SessionId == _lastSessionId);
        var sessionId = _lastSessionId;
        var label = session?.Label ?? sessionId;
        _idleTimer = new System.Threading.Timer(_ =>
        {
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                _viewModel.UpdateSessionStatus(sessionId, ClaudeStatus.Idle, label);
            });
        }, null, 30000, Timeout.Infinite);
    }

    private async Task ListenLoop(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var context = await _listener!.GetContextAsync();
                _ = Task.Run(() => HandleRequest(context), cancellationToken);
            }
            catch (HttpListenerException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
        }
    }

    private async Task HandleRequest(HttpListenerContext context)
    {
        try
        {
            if (context.Request.HttpMethod == "GET" && context.Request.Url?.AbsolutePath == "/sessions")
            {
                var sessions = _viewModel.ActiveSessions.Select(s => new
                {
                    s.SessionId,
                    s.Label,
                    Status = s.Status.ToString(),
                    s.LastUpdate
                });
                var json = JsonSerializer.Serialize(sessions, new JsonSerializerOptions { WriteIndented = true });
                context.Response.StatusCode = 200;
                context.Response.ContentType = "application/json";
                await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(json));
            }
            else if (context.Request.HttpMethod == "DELETE" && context.Request.Url?.AbsolutePath.StartsWith("/sessions/") == true)
            {
                var path = context.Request.Url.AbsolutePath;
                var sessionId = path.Substring("/sessions/".Length);
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    _viewModel.RemoveSession(sessionId);
                });
                context.Response.StatusCode = 200;
                await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes("OK"));
            }
            else if (context.Request.HttpMethod == "POST" && context.Request.Url?.AbsolutePath == "/status")
            {
                using var reader = new StreamReader(context.Request.InputStream, context.Request.ContentEncoding);
                var body = await reader.ReadToEndAsync();
                var statusUpdate = JsonSerializer.Deserialize<StatusUpdate>(body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (statusUpdate?.Status != null)
                {
                    var status = ParseStatus(statusUpdate.Status);
                    var sessionId = statusUpdate.SessionId ?? "default";
                    var label = statusUpdate.Label ?? sessionId;

                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        _viewModel.UpdateSessionStatus(sessionId, status, label);
                    });

                    _lastSessionId = sessionId;

                    if (status != ClaudeStatus.Initialization)
                    {
                        RestartIdleTimer();
                    }
                }

                context.Response.StatusCode = 200;
                await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes("OK"));
            }
            else
            {
                context.Response.StatusCode = 404;
            }
        }
        catch (Exception ex)
        {
            context.Response.StatusCode = 500;
            await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(ex.Message));
        }
        finally
        {
            context.Response.Close();
        }
    }

    private static ClaudeStatus ParseStatus(string status)
    {
        return status.ToLower() switch
        {
            "idle" => ClaudeStatus.Idle,
            "thinking" or "analyzing" => ClaudeStatus.Thinking,
            "executing" or "busy" or "working" => ClaudeStatus.Executing,
            "generating" or "writing" => ClaudeStatus.Generating,
            "waiting" or "blocked" => ClaudeStatus.Waiting,
            "success" or "completed" => ClaudeStatus.Success,
            "error" or "failed" => ClaudeStatus.Failed,
            _ => ClaudeStatus.Initialization
        };
    }

    private class StatusUpdate
    {
        public string? Status { get; set; }
        public string? SessionId { get; set; }
        public string? Label { get; set; }
    }
}
