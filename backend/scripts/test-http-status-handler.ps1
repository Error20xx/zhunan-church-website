$listener = [Net.HttpListener]::new()
$listener.Prefixes.Add('http://127.0.0.1:5197/')
$listener.Start()
try {
    foreach ($method in @('GET', 'POST', 'PUT', 'DELETE')) {
        $job = Start-Job -ScriptBlock { param($verb) try { Invoke-WebRequest -Method $verb -Uri 'http://127.0.0.1:5197/admin-test' -UseBasicParsing -ErrorAction Stop | Out-Null; 200 } catch { [int]$_.Exception.Response.StatusCode } } -ArgumentList $method
        $context = $listener.GetContext()
        $context.Response.StatusCode = 403
        $context.Response.Close()
        Wait-Job $job -Timeout 10 | Out-Null
        $status = Receive-Job $job
        Remove-Job $job -Force
        if ([int]$status -ne 403) { throw "$method expected HTTP 403, got $status" }
        Write-Output "$method simulated response: HTTP 403"
    }
}
finally { $listener.Stop(); $listener.Close() }
