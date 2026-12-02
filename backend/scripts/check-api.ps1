<#
 Smoke test for the deployed Pitaya Pro API (PP-048 / PP-052).
   .\check-api.ps1                  full check; creates and deletes a temporary farm
   .\check-api.ps1 -Marker          creates a farm named "PP048 Restart Marker" and leaves it
   .\check-api.ps1 -CheckMarker     after restarting the service: confirms the marker survived, then deletes it
 Works in Windows PowerShell 5.1 and PowerShell 7. Credentials are typed at a prompt, never stored.
#>
param(
    [string]$Api = "https://pitaya-pro.onrender.com",
    [switch]$Marker,
    [switch]$CheckMarker
)

$script:fail = 0
function Result($ok, $name, $detail) {
    if ($ok) { Write-Host ("PASS  " + $name) -ForegroundColor Green }
    else { Write-Host ("FAIL  " + $name + "  -> " + $detail) -ForegroundColor Red; $script:fail++ }
}

function Call($method, $path, $body, $token, $raw) {
    $req = [System.Net.HttpWebRequest]::Create($Api + $path)
    $req.Method = $method
    $req.Timeout = 90000
    if ($token) { $req.Headers.Add("Authorization", "Bearer " + $token) }
    if ($null -ne $body) {
        $bytes = [Text.Encoding]::UTF8.GetBytes($body)
        $req.ContentType = "application/json"
        $req.ContentLength = $bytes.Length
        $s = $req.GetRequestStream(); $s.Write($bytes, 0, $bytes.Length); $s.Close()
    }
    try { $resp = $req.GetResponse() }
    catch [System.Net.WebException] {
        if ($null -eq $_.Exception.Response) { return @{ Status = 0; Body = $_.Exception.Message } }
        $resp = $_.Exception.Response
    }
    $text = (New-Object IO.StreamReader($resp.GetResponseStream())).ReadToEnd()
    $code = [int]$resp.StatusCode
    $resp.Close()
    return @{ Status = $code; Body = $text }
}

function LooksLikeStackTrace($t) { return ($t -match "\bat [A-Za-z_.]+\(|\.cs:line|Exception:|StackTrace|System\.|Npgsql") }

Write-Host "Testing $Api (first request may take about a minute while Render/Neon wake up)`n"

# 1 health
$r = Call "GET" "/health" $null $null
Result ($r.Status -eq 200 -and $r.Body -match "Healthy") "Health endpoint is Healthy" ("status " + $r.Status)

# 2 no token
$r = Call "GET" "/api/farms" $null $null
Result ($r.Status -eq 401) "Farms without a token returns 401" ("status " + $r.Status)

# 3 malformed body: no stack trace
$r = Call "POST" "/api/auth/login" "{bad json" $null
Result ($r.Status -ge 400 -and $r.Status -lt 500 -and -not (LooksLikeStackTrace $r.Body)) "Malformed JSON gives a clean 4xx, no stack trace" ("status " + $r.Status + " body " + $r.Body.Substring(0, [Math]::Min(120, $r.Body.Length)))

# 4 swagger hidden (informational)
$r = Call "GET" "/swagger/index.html" $null $null
Write-Host ("INFO  Swagger page status: " + $r.Status + " (404 = hidden, i.e. Production)") -ForegroundColor Yellow

# credentials
$email = Read-Host "Test account email"
$sec = Read-Host "Password" -AsSecureString
$pw = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec))

# 5 wrong password
$bad = (@{ email = $email; password = ($pw + "x") } | ConvertTo-Json)
$r = Call "POST" "/api/auth/login" $bad $null
Result ($r.Status -eq 401 -and -not (LooksLikeStackTrace $r.Body)) "Wrong password returns a clean 401" ("status " + $r.Status)

# 6 login
$r = Call "POST" "/api/auth/login" (@{ email = $email; password = $pw } | ConvertTo-Json) $null
$tok = $null
if ($r.Status -eq 200) { $tok = ($r.Body | ConvertFrom-Json).accessToken }
Result ($r.Status -eq 200 -and $tok) "Login returns an access token" ("status " + $r.Status)
if (-not $tok) { Write-Host "`nCannot continue without a token."; exit 1 }

# 7 bad id: no stack trace
$r = Call "GET" "/api/farms/abc" $null $tok
Result (($r.Status -eq 404 -or $r.Status -eq 400) -and -not (LooksLikeStackTrace $r.Body)) "Invalid farm id gives a clean 4xx, no stack trace" ("status " + $r.Status)

function FindFarm($name, $tok) {
    $r = Call "GET" "/api/farms" $null $tok
    if ($r.Status -ne 200) { return $null }
    $list = $r.Body | ConvertFrom-Json
    return @($list) | Where-Object { $_.farmName -eq $name } | Select-Object -First 1
}

if ($CheckMarker) {
    $f = FindFarm "PP048 Restart Marker" $tok
    Result ($null -ne $f) "Marker farm survived the restart (data is in the real database)" "marker farm not found"
    if ($f) { $d = Call "DELETE" ("/api/farms/" + $f.farmId) $null $tok; Result ($d.Status -eq 204) "Marker farm deleted" ("status " + $d.Status) }
}
elseif ($Marker) {
    $r = Call "POST" "/api/farms" (@{ farmName = "PP048 Restart Marker" } | ConvertTo-Json) $tok
    Result ($r.Status -eq 201) "Marker farm created. Now restart the service in Render, then run with -CheckMarker" ("status " + $r.Status + " " + $r.Body)
}
else {
    $name = "PP048 Check " + (Get-Date -Format "HHmmss")
    $r = Call "POST" "/api/farms" (@{ farmName = $name } | ConvertTo-Json) $tok
    Result ($r.Status -eq 201) "Create farm" ("status " + $r.Status + " " + $r.Body)
    $f = FindFarm $name $tok
    Result ($null -ne $f) "Created farm appears in the list" "not found"
    if ($f) {
        $d = Call "DELETE" ("/api/farms/" + $f.farmId) $null $tok
        Result ($d.Status -eq 204) "Delete the temporary farm" ("status " + $d.Status)
        $f2 = FindFarm $name $tok
        Result ($null -eq $f2) "Deleted farm is gone" "still listed"
    }
}

Write-Host ""
if ($script:fail -eq 0) { Write-Host "All checks passed." -ForegroundColor Green } else { Write-Host ("$script:fail check(s) failed.") -ForegroundColor Red }
