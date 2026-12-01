param(
    [Parameter(Mandatory = $true)][string]$ProjectUrl,
    [Parameter(Mandatory = $true)][string]$Email,
    [Parameter(Mandatory = $true)][string]$ApiBaseUrl
)

function Invoke-SafeRequest([string]$Method, [string]$Uri, $Headers = $null, $Body = $null) {
    try {
        $params = @{ Method = $Method; Uri = $Uri; UseBasicParsing = $true; ErrorAction = 'Stop' }
        if ($Headers) { $params.Headers = $Headers }
        if ($null -ne $Body) {
            $params.ContentType = 'application/json; charset=utf-8'
            $params.Body = [Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 8))
        }
        $response = Invoke-WebRequest @params
        return [pscustomobject]@{ Connected = $true; Status = [int]$response.StatusCode; Body = $response.Content }
    } catch {
        if ($_.Exception.Response) {
            $errorBody = $null
            try { $reader = [IO.StreamReader]::new($_.Exception.Response.GetResponseStream()); $errorBody = $reader.ReadToEnd(); $reader.Dispose() } catch { }
            return [pscustomobject]@{ Connected = $true; Status = [int]$_.Exception.Response.StatusCode; Body = $errorBody }
        }
        return [pscustomobject]@{ Connected = $false; Status = $null; Body = $null; Error = $_.Exception.Message }
    }
}

$base = $ApiBaseUrl.TrimEnd('/')
$health = Invoke-SafeRequest GET "$base/api/health"
if (-not $health.Connected) { Write-Error "API connection failed: $($health.Error). Check ApiBaseUrl and port."; exit 1 }
if ($health.Status -ne 200) { Write-Error "API Health returned HTTP $($health.Status). Start the API first."; exit 1 }
Write-Output 'API Health: HTTP 200'

$securePassword = Read-Host 'Supabase password' -AsSecureString
$ptr = [IntPtr]::Zero; $password = $null; $login = $null
try {
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
    $password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)
    if ([string]::IsNullOrWhiteSpace($env:SUPABASE_PUBLISHABLE_KEY)) { throw 'SUPABASE_PUBLISHABLE_KEY is not set.' }
    $body = @{ email = $Email; password = $password }
    $auth = Invoke-SafeRequest POST "$($ProjectUrl.TrimEnd('/'))/auth/v1/token?grant_type=password" @{ apikey = $env:SUPABASE_PUBLISHABLE_KEY } $body
    if (-not $auth.Connected) { throw "Supabase Auth connection failed: $($auth.Error)" }
    if ($auth.Status -ne 200) { throw "Supabase Auth login failed (HTTP $($auth.Status))." }
    $login = $auth.Body | ConvertFrom-Json
    $headers = @{ Authorization = "Bearer $($login.access_token)" }
    foreach ($path in @('api/admin/me', 'api/admin/testimonies')) {
        $result = Invoke-SafeRequest GET "$base/$path" $headers
        if (-not $result.Connected) { Write-Output "$path : API connection failed: $($result.Error)" }
        else { Write-Output "$path : HTTP $($result.Status)" }
    }
} finally {
    if ($ptr -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
    $securePassword = $null; $password = $null; $login = $null; $body = $null; $headers = $null
}
