# Gửi vài phiên quét liên tiếp rồi theo dõi chúng được xử lý lần lượt.
# Ghi dữ liệu thật (assignment_id = DEMO_QUEUE) vào database mà API đang dùng.
param(
    [int]$Count = 3,
    [string]$BaseUrl = "http://localhost:5193"
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$settings = Get-Content "$root/srcs/backend/CodeSimilarity.Api/appsettings.Local.json" -Raw | ConvertFrom-Json
$headers = @{ "X-API-Key" = $settings.Api.Key }
$body = (Get-Content "$root/docs/api/examples/post-scan.request.json" -Raw -Encoding UTF8 | ConvertFrom-Json).body
$body.assignment_id = "DEMO_QUEUE"
$json = $body | ConvertTo-Json -Depth 5
$url = "$BaseUrl/api/v1/similarity/scans"

$ids = @(foreach ($i in 1..$Count) {
    $id = (Invoke-RestMethod $url -Method Post -Headers $headers -ContentType "application/json" -Body $json).scan_id
    Write-Host "POST #$i -> $id"
    $id
})

$clock = [Diagnostics.Stopwatch]::StartNew()
do {
    $statuses = @(foreach ($id in $ids) { (Invoke-RestMethod "$url/$id" -Headers $headers).status })
    $line = (1..$Count | ForEach-Object { "#$_ $($statuses[$_ - 1])" }) -join " | "
    Write-Host ("{0,5:N1}s  {1}" -f $clock.Elapsed.TotalSeconds, $line)
    $pending = $statuses -contains "processing"
    if ($pending) { Start-Sleep -Seconds 2 }
} while ($pending -and $clock.Elapsed.TotalMinutes -lt 5)
