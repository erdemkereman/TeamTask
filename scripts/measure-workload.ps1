param(
    [string]$BaseUrl = "http://localhost:5194",
    [ValidateRange(1, 1000)]
    [int]$Iterations = 10,
    [ValidateRange(0, 100)]
    [int]$Warmup = 3
)

$ErrorActionPreference = "Stop"
$uri = "$($BaseUrl.TrimEnd('/'))/api/reports/workload"
$headers = @{"X-User-Id" = "1"}

# Run against the dedicated, freshly seeded benchmark database.
$expected = @{
    1 = @{ Open = 2223; Overdue = 1112; Average = 4.47841726618705 }
    2 = @{ Open = 2222; Overdue = 1112; Average = 4.47841726618705 }
    3 = @{ Open = 2222; Overdue = 1112; Average = 4.47841726618705 }
    4 = @{ Open = 0; Overdue = 0; Average = $null }
}

function Assert-WorkloadReport($report) {
    if (@($report).Count -ne 4) {
        throw "Expected exactly four users. Check the benchmark database."
    }

    foreach ($userId in 1..4) {
        $matches = @($report | Where-Object { $_.userId -eq $userId })
        if ($matches.Count -ne 1) {
            throw "Expected a single report row for user $userId."
        }

        $row = $matches[0]
        $item = $expected[$userId]

        if ($row.openTaskCount -ne $item.Open -or $row.overdueTaskCount -ne $item.Overdue) {
            throw "Unexpected task counts for user $userId. Use fresh, unmodified benchmark data."
        }

        if ($null -eq $item.Average) {
            if ($null -ne $row.averageCompletionHours) {
                throw "Expected null average for user $userId."
            }
        }
        elseif ($null -eq $row.averageCompletionHours -or
                [Math]::Abs([double]$row.averageCompletionHours - $item.Average) -gt 0.0001) {
            throw "Unexpected average completion time for user $userId."
        }
    }
}

for ($i = 0; $i -lt $Warmup; $i++) {
    $report = Invoke-RestMethod -Uri $uri -Headers $headers -Method Get
    Assert-WorkloadReport $report
}

$durations = @()
for ($i = 0; $i -lt $Iterations; $i++) {
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $report = Invoke-RestMethod -Uri $uri -Headers $headers -Method Get
    $watch.Stop()

    Assert-WorkloadReport $report
    $durations += $watch.Elapsed.TotalMilliseconds
}

$ordered = @($durations | Sort-Object)
$middle = [int][Math]::Floor($Iterations / 2)
if ($Iterations % 2 -eq 0) {
    $median = ($ordered[$middle - 1] + $ordered[$middle]) / 2
}
else {
    $median = $ordered[$middle]
}
$p95Index = [int][Math]::Ceiling($Iterations * 0.95) - 1
$stats = $durations | Measure-Object -Minimum -Maximum -Average

Write-Host "Workload report values verified against the 10,000-task fixture."
$report | Format-Table userId, username, openTaskCount, overdueTaskCount, averageCompletionHours

[PSCustomObject]@{
    WarmupRequests = $Warmup
    MeasuredRequests = $Iterations
    MinMs = [Math]::Round($stats.Minimum, 2)
    MeanMs = [Math]::Round($stats.Average, 2)
    MedianMs = [Math]::Round($median, 2)
    P95Ms = [Math]::Round($ordered[$p95Index], 2)
    MaxMs = [Math]::Round($stats.Maximum, 2)
}
