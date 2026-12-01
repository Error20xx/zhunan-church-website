param(
    [Parameter(Mandatory = $true)][ValidateSet('Admin', 'User')][string]$Role,
    [Parameter(Mandatory = $true)][string]$ProjectUrl,
    [Parameter(Mandatory = $true)][string]$Email,
    [Parameter(Mandatory = $true)][string]$ApiBaseUrl
)

function Invoke-SafeRequest([string]$Method, [string]$Uri, $Headers = $null, $Body = $null) {
    try {
        $p = @{ Method = $Method; Uri = $Uri; UseBasicParsing = $true; ErrorAction = 'Stop' }
        if ($Headers) { $p.Headers = $Headers }
        if ($null -ne $Body) {
            $p.ContentType = 'application/json; charset=utf-8'
            $json = $Body | ConvertTo-Json -Depth 8
            $p.Body = [Text.Encoding]::UTF8.GetBytes($json)
        }
        $r = Invoke-WebRequest @p
        return [pscustomobject]@{ Connected = $true; Status = [int]$r.StatusCode; Body = $r.Content }
    } catch {
        if ($_.Exception.Response) {
            $errorBody = $null
            try { $reader = [IO.StreamReader]::new($_.Exception.Response.GetResponseStream()); $errorBody = $reader.ReadToEnd(); $reader.Dispose() } catch { }
            return [pscustomobject]@{ Connected = $true; Status = [int]$_.Exception.Response.StatusCode; Body = $errorBody }
        }
        return [pscustomobject]@{ Connected = $false; Status = $null; Body = $null; Error = $_.Exception.Message }
    }
}

$base = $ApiBaseUrl.TrimEnd('/'); $createdId = $null; $headers = $null
$health = Invoke-SafeRequest GET "$base/api/health"
if (-not $health.Connected -or $health.Status -ne 200) { throw "API Health failed (HTTP $($health.Status)). Check API and port." }
if ([string]::IsNullOrWhiteSpace($env:SUPABASE_PUBLISHABLE_KEY)) { throw 'SUPABASE_PUBLISHABLE_KEY is not set.' }
$securePassword = Read-Host 'Supabase password' -AsSecureString; $ptr = [IntPtr]::Zero; $password = $null; $login = $null
try {
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
    $password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)
    $auth = Invoke-SafeRequest POST "$($ProjectUrl.TrimEnd('/'))/auth/v1/token?grant_type=password" @{ apikey = $env:SUPABASE_PUBLISHABLE_KEY } @{ email = $Email; password = $password }
    if (-not $auth.Connected -or $auth.Status -ne 200) { throw "Supabase Auth login failed (HTTP $($auth.Status))." }
    $login = $auth.Body | ConvertFrom-Json; $headers = @{ Authorization = "Bearer $($login.access_token)" }

    if ($Role -eq 'User') {
        foreach ($method in @('GET', 'POST', 'PUT', 'DELETE')) {
            $body = @{ title = 'Unauthorized test'; excerpt = 'Must not be processed'; author = 'Test'; category = ([char]0x5f97) + ([char]0x6551); date = '2026-11-27'; content = @('Test'); isPublished = $false }
            $target = if ($method -eq 'POST') { "$base/api/admin/testimonies" } else { "$base/api/admin/testimonies/999999999" }
            $requestBody = if ($method -in @('POST', 'PUT')) { $body } else { $null }
            $result = Invoke-SafeRequest $method $target $headers $requestBody
            if ($result.Status -ne 403) { throw "User $method expected HTTP 403, got $($result.Status)." }
            Write-Output "User ${method}: HTTP 403"
        }
        return
    }

    $me = Invoke-SafeRequest GET "$base/api/admin/me" $headers
    if ($me.Status -ne 200) { throw "Admin /me expected HTTP 200, got $($me.Status)." }
    $list = Invoke-SafeRequest GET "$base/api/admin/testimonies" $headers
    if ($list.Status -ne 200) { throw "Admin list expected HTTP 200, got $($list.Status)." }
    $listJson = $list.Body | ConvertFrom-Json
    if ($listJson.totalCount -ne 5) { throw "Expected 5 seed rows, got $($listJson.totalCount)." }
    Write-Output 'Admin /me: HTTP 200'; Write-Output 'Admin list: HTTP 200, 5 rows'

    $unique = "Phase4-CRUD-Test-$([Guid]::NewGuid())"
    $payload = @{ title = $unique; excerpt = 'Temporary Phase 4 test article.'; author = 'Automated test'; category = ([char]0x5f97) + ([char]0x6551); date = '2026-11-27'; image = $null; featured = $false; content = @('First test paragraph.', 'Second test paragraph.'); isPublished = $false }
    $created = Invoke-SafeRequest POST "$base/api/admin/testimonies" $headers $payload
    if ($created.Status -ne 201) {
        if ($created.Body) {
            try {
                $problem = $created.Body | ConvertFrom-Json
                if ($problem.errors) { throw "Create expected HTTP 201, got $($created.Status). Validation: $($problem.errors | ConvertTo-Json -Compress)" }
            } catch { if ($_.Exception.Message.StartsWith('Create expected')) { throw } }
        }
        throw "Create expected HTTP 201, got $($created.Status)."
    }
    $createdJson = $created.Body | ConvertFrom-Json; $createdId = $createdJson.id
    if ($createdJson.isPublished) { throw 'New article must be a draft.' }
    Write-Output "Create: HTTP 201, id $createdId"
    $get = Invoke-SafeRequest GET "$base/api/admin/testimonies/$createdId" $headers
    if ($get.Status -ne 200) { throw "Get created article expected HTTP 200, got $($get.Status)." }
    Start-Sleep -Milliseconds 1100
    $payload.title = "$unique-Updated"; $payload.content = @('Updated first paragraph.', 'Updated second paragraph.')
    $updated = Invoke-SafeRequest PUT "$base/api/admin/testimonies/$createdId" $headers $payload
    if ($updated.Status -ne 200) {
        if ($updated.Body) {
            try {
                $problem = $updated.Body | ConvertFrom-Json
                if ($problem.errors) { throw "Update expected HTTP 200, got $($updated.Status). Validation: $($problem.errors | ConvertTo-Json -Compress)" }
            } catch { if ($_.Exception.Message.StartsWith('Update expected')) { throw } }
        }
        throw "Update expected HTTP 200, got $($updated.Status)."
    }
    $updatedJson = $updated.Body | ConvertFrom-Json
    if ([Math]::Abs(([DateTime]::Parse($updatedJson.createdAt) - [DateTime]::Parse($createdJson.createdAt)).TotalMilliseconds) -gt 2) { throw 'CreatedAt changed.' }
    if ([DateTime]::Parse($updatedJson.updatedAt) -le [DateTime]::Parse($createdJson.updatedAt)) { throw 'UpdatedAt did not advance.' }
    Write-Output 'Update: HTTP 200, CreatedAt preserved, UpdatedAt advanced'
    $deleted = Invoke-SafeRequest DELETE "$base/api/admin/testimonies/$createdId" $headers
    if ($deleted.Status -ne 204) { throw "Delete expected HTTP 204, got $($deleted.Status)." }
    $missing = Invoke-SafeRequest GET "$base/api/admin/testimonies/$createdId" $headers
    if ($missing.Status -ne 404) { throw "Deleted article expected HTTP 404, got $($missing.Status)." }
    $final = (Invoke-SafeRequest GET "$base/api/admin/testimonies" $headers).Body | ConvertFrom-Json
    if ($final.totalCount -ne 5) { throw "Expected 5 rows after cleanup, got $($final.totalCount)." }
    Write-Output 'Delete: HTTP 204; follow-up HTTP 404; database restored to 5 rows'
}
finally {
    if ($createdId -and $headers) { [void](Invoke-SafeRequest DELETE "$base/api/admin/testimonies/$createdId" $headers) }
    if ($ptr -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
    $securePassword = $null; $password = $null; $login = $null; $headers = $null
}
