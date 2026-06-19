using System.Net.Http;
using System.Text;

string status = "idle";
string sessionId = "default";
bool isNotification = false;
bool isRemove = false;

for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "-Status" && i + 1 < args.Length)
        status = args[++i];
    else if (args[i] == "-Notification")
        isNotification = true;
    else if (args[i] == "-Remove")
        isRemove = true;
}

string? notificationType = null;
try
{
    var raw = Console.In.ReadToEnd();
    if (!string.IsNullOrWhiteSpace(raw))
    {
        // Quick parse session_id without System.Text.Json
        var idx = raw.IndexOf("session_id", StringComparison.Ordinal);
        if (idx >= 0)
        {
            var start = raw.IndexOf('"', idx + 11);
            var end = raw.IndexOf('"', start + 1);
            if (start >= 0 && end > start)
                sessionId = raw.Substring(start + 1, end - start - 1);
        }

        if (isNotification)
        {
            // Parse notification_type from stdin JSON
            var ntIdx = raw.IndexOf("notification_type", StringComparison.Ordinal);
            if (ntIdx >= 0)
            {
                var ntStart = raw.IndexOf('"', ntIdx + 18);
                var ntEnd = raw.IndexOf('"', ntStart + 1);
                if (ntStart >= 0 && ntEnd > ntStart)
                    notificationType = raw.Substring(ntStart + 1, ntEnd - ntStart - 1);
            }
        }
    }
}
catch { }

if (isNotification)
{
    status = notificationType switch
    {
        "permission_prompt" => "waiting",
        "idle_prompt" => "thinking",
        _ => "busy"
    };
}

var projectDir = Environment.GetEnvironmentVariable("CLAUDE_PROJECT_DIR");
var label = !string.IsNullOrEmpty(projectDir) ? Path.GetFileName(projectDir) : "ClaudeStatusLights";

// Build JSON manually to avoid reflection-based serialization
var body = $"{{\"status\":\"{status}\",\"sessionId\":\"{sessionId}\",\"label\":\"{label}\"}}";

using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
try
{
    if (isRemove)
    {
        await client.DeleteAsync($"http://localhost:18080/sessions/{sessionId}");
    }
    else
    {
        await client.PostAsync("http://localhost:18080/status",
            new StringContent(body, Encoding.UTF8, "application/json"));
    }
}
catch { }
