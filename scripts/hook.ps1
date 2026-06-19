param(
    [Parameter(Mandatory=$true)]
    [string]$Status
)

$sessionId = "default"
$label = "unknown"

try {
    $raw = [Console]::In.ReadToEnd()
    $json = $raw | ConvertFrom-Json
    if ($json.session_id) { $sessionId = $json.session_id }
} catch {}

if ($env:CLAUDE_PROJECT_DIR) {
    $label = Split-Path $env:CLAUDE_PROJECT_DIR -Leaf
}

$body = @{ status = $Status; sessionId = $sessionId; label = $label } | ConvertTo-Json -Compress

try {
    Invoke-RestMethod -Uri "http://localhost:18080/status" -Method Post -Body $body -ContentType "application/json" -TimeoutSec 2 | Out-Null
} catch {}
