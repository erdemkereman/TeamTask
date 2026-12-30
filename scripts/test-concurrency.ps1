param(
    [ValidateRange(1, 20)]
    [int]$Rounds = 3
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Net.Http
$baseUrl = "http://localhost:5195/api/workitems"
$headers = @{"X-User-Id" = "1"}
$created = New-Object 'System.Collections.Generic.List[int]'
$client = [System.Net.Http.HttpClient]::new()
$client.Timeout = [TimeSpan]::FromSeconds(60)

function Assert-That($condition, [string]$message) {
    if (-not $condition) {
        throw $message
    }
}

function New-FixtureTask([string]$title, [int]$userId, [bool]$active = $false) {
    $body = @{
        title = "Concurrency $title"
        assignedUserId = $userId
        priority = 1
        dueDate = [DateTime]::UtcNow.AddDays(7).ToString("o")
    } | ConvertTo-Json
    $item = Invoke-RestMethod -Uri $baseUrl -Method Post -Headers $headers -ContentType "application/json" -Body $body
    $created.Add([int]$item.id)
    if ($active) {
        $null = Invoke-RestMethod -Uri "$baseUrl/$($item.id)/status" -Method Patch -Headers $headers -ContentType "application/json" -Body '{"status":1}'
    }
    return $item
}

function New-ApiRequest([string]$method, [string]$path, [int]$userId, [string]$json) {
    $request = [System.Net.Http.HttpRequestMessage]::new(
        [System.Net.Http.HttpMethod]::new($method),
        [Uri]"$baseUrl$path"
    )
    $request.Headers.Add("X-User-Id", [string]$userId)
    $request.Content = [System.Net.Http.StringContent]::new(
        $json, [System.Text.Encoding]::UTF8, "application/json"
    )
    return $request
}

function Invoke-Pair($first, $second) {
    $firstResponse = $null
    $secondResponse = $null
    try {
        $firstPending = $client.SendAsync($first)
        $secondPending = $client.SendAsync($second)
        $responses = [System.Threading.Tasks.Task]::WhenAll(
            [System.Threading.Tasks.Task[]]@($firstPending, $secondPending)
        )
        $null = $responses.GetAwaiter().GetResult()
        $firstResponse = $firstPending.GetAwaiter().GetResult()
        $secondResponse = $secondPending.GetAwaiter().GetResult()

        $firstBody = $firstResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        $secondBody = $secondResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult()

        return [pscustomobject]@{
            First = [int]$firstResponse.StatusCode
            Second = [int]$secondResponse.StatusCode
            FirstBody = $firstBody
            SecondBody = $secondBody
        }
    }
    finally {
        if ($null -ne $firstResponse) { $firstResponse.Dispose() }
        if ($null -ne $secondResponse) { $secondResponse.Dispose() }
        $first.Dispose()
        $second.Dispose()
    }
}

function Assert-Pair($result, [int]$firstSuccess = 200, [int]$secondSuccess = 200) {
    $valid = ($result.First -eq $firstSuccess -and $result.Second -eq 409) -or
             ($result.First -eq 409 -and $result.Second -eq $secondSuccess)
    Assert-That $valid "Unexpected responses: $($result.First) / $($result.Second). $($result.FirstBody) $($result.SecondBody)"
}

function Get-ActiveCount([int]$userId) {
    $items = Invoke-RestMethod -Uri "${baseUrl}?status=1&assignedUserId=$userId&pageSize=100" -Headers $headers
    return @($items | Where-Object { $null -ne $_ }).Count
}

function Get-StartHistoryCount([int]$id) {
    $history = Invoke-RestMethod -Uri "$baseUrl/$id/history" -Headers $headers
    return @($history | Where-Object { $_.oldStatus -eq 0 -and $_.newStatus -eq 1 }).Count
}

function Get-ReassignBody($item, [int]$userId) {
    return @{
        title = $item.title
        assignedUserId = $userId
        priority = $item.priority
        dueDate = $item.dueDate
    } | ConvertTo-Json -Compress
}

function Remove-Fixtures {
    foreach ($id in $created.ToArray()) {
        $null = Invoke-RestMethod -Uri "$baseUrl/$id" -Headers $headers -Method Delete
        $null = $created.Remove($id)
    }
}

try {
    $existing = Invoke-RestMethod -Uri "${baseUrl}?pageSize=1" -Headers $headers
    Assert-That (@($existing | Where-Object { $null -ne $_ }).Count -eq 0) "Use an empty dedicated TeamTaskConcurrencyDb on port 5195."

    for ($round = 1; $round -le $Rounds; $round++) {
        $null = New-FixtureTask "base 1" 2 $true
        $null = New-FixtureTask "base 2" 2 $true
        $a = New-FixtureTask "start A" 2
        $b = New-FixtureTask "start B" 2

        $result = Invoke-Pair (
            New-ApiRequest "PATCH" "/$($a.id)/status" 2 '{"status":1}'
        ) (
            New-ApiRequest "PATCH" "/$($b.id)/status" 1 '{"status":1}'
        )

        Assert-Pair $result
        Assert-That ((Get-ActiveCount 2) -eq 3) "Start/start: WIP count is not 3."
        $historyCount = (Get-StartHistoryCount $a.id) + (Get-StartHistoryCount $b.id)
        Assert-That ($historyCount -eq 1) "Start/start: expected only one committed status history."
        Write-Host "Round $round - Start/start: $($result.First) / $($result.Second), WIP=3, history=1"
        Remove-Fixtures

        $null = New-FixtureTask "base 1" 2 $true
        $null = New-FixtureTask "base 2" 2 $true
        $a = New-FixtureTask "start A" 2
        $b = New-FixtureTask "reassign B" 3 $true

        $result = Invoke-Pair (
            New-ApiRequest "PATCH" "/$($a.id)/status" 2 '{"status":1}'
        ) (
            New-ApiRequest "PUT" "/$($b.id)" 1 (Get-ReassignBody $b 2)
        )
        Assert-Pair $result
        Assert-That ((Get-ActiveCount 2) -eq 3) "Start/reassign: WIP count is not 3."
        $expectedHistory = [int]($result.First -eq 200)
        Assert-That ((Get-StartHistoryCount $a.id) -eq $expectedHistory) "Start/reassign: wrong status history."
        $persisted = Invoke-RestMethod -Uri "$baseUrl/$($b.id)" -Headers $headers
        $expectedAssignee = if ($result.Second -eq 200) { 2 } else { 3 }
        Assert-That ($persisted.assignedUserId -eq $expectedAssignee) "Start/reassign: wrong persisted assignee."
        Write-Host "Round $round - Start/reassign: $($result.First) / $($result.Second), WIP=3"
        Remove-Fixtures

        $null = New-FixtureTask "base 1" 2 $true
        $null = New-FixtureTask "base 2" 2 $true
        $a = New-FixtureTask "reassign A" 3 $true
        $b = New-FixtureTask "reassign B" 4 $true

        $result = Invoke-Pair (
            New-ApiRequest "PUT" "/$($a.id)" 1 (Get-ReassignBody $a 2)
        ) (
            New-ApiRequest "PUT" "/$($b.id)" 1 (Get-ReassignBody $b 2)
        )
        Assert-Pair $result
        Assert-That ((Get-ActiveCount 2) -eq 3) "Reassign/reassign: WIP count is not 3."
        Write-Host "Round $round - Reassign/reassign: $($result.First) / $($result.Second), WIP=3"
        Remove-Fixtures

        $null = New-FixtureTask "full target 1" 3 $true
        $null = New-FixtureTask "full target 2" 3 $true
        $null = New-FixtureTask "full target 3" 3 $true
        $a = New-FixtureTask "same work item" 2

        $result = Invoke-Pair (
            New-ApiRequest "PATCH" "/$($a.id)/status" 1 '{"status":1}'
        ) (
            New-ApiRequest "PUT" "/$($a.id)" 1 (Get-ReassignBody $a 3)
        )
        Assert-Pair $result
        Assert-That ((Get-ActiveCount 3) -eq 3) "Same task: target WIP count changed."
        $persisted = Invoke-RestMethod -Uri "$baseUrl/$($a.id)" -Headers $headers
        if ($result.First -eq 200) {
            Assert-That ($persisted.status -eq 1 -and $persisted.assignedUserId -eq 2) "Same task: start was not persisted correctly."
        } else {
            Assert-That ($persisted.status -eq 0 -and $persisted.assignedUserId -eq 3) "Same task: reassignment was not persisted correctly."
        }
        Write-Host "Round $round - Same-task start/reassign: $($result.First) / $($result.Second), target WIP=3"
        Remove-Fixtures

        $a = New-FixtureTask "complete or add subtask" 2 $true

        $result = Invoke-Pair (
            New-ApiRequest "PATCH" "/$($a.id)/status" 2 '{"status":2}'
        ) (
            New-ApiRequest "POST" "/$($a.id)/subtasks" 1 '{"title":"Concurrent subtask"}'
        )
        Assert-Pair $result 200 201
        $persisted = Invoke-RestMethod -Uri "$baseUrl/$($a.id)" -Headers $headers
        $subtasks = Invoke-RestMethod -Uri "$baseUrl/$($a.id)/subtasks" -Headers $headers
        $unfinishedCount = @($subtasks | Where-Object { $null -ne $_ -and -not $_.isCompleted }).Count
        if ($result.First -eq 200) {
            Assert-That ($persisted.status -eq 2 -and $unfinishedCount -eq 0) "Done task has incomplete subtasks."
        } else {
            Assert-That ($persisted.status -eq 1 -and $unfinishedCount -eq 1) "Subtask creation was not persisted correctly."
        }
        Write-Host "Round $round - Complete/add subtask: $($result.First) / $($result.Second)"
        Remove-Fixtures
    }

    Write-Host "PASS: $($Rounds * 5) concurrent request pairs; all persisted-state checks passed."
}
finally {
    try {
        Remove-Fixtures
    }
    finally {
        $client.Dispose()
    }
}
