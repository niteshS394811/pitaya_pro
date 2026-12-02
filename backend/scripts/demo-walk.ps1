<#
 PP-052: walks the 26 Oct demo flow against the deployed API and checks every call.
   register -> log in -> stay logged in (refresh) -> create a farm -> add 2 blocks
   -> edit a block -> show the saved rows -> log out -> clean up
   .\demo-walk.ps1                      uses a throwaway account it registers itself
   .\demo-walk.ps1 -Email you@x.com     uses an existing account (asks for the password)
   .\demo-walk.ps1 -Api http://localhost:5066
 Works in Windows PowerShell 5.1 and PowerShell 7. Passwords are never printed or saved.
 A throwaway account stays in the database (there is no delete-account endpoint);
 its farm and blocks are deleted. Rows named "PP052 ..." can be removed by hand.
#>
param(
    [string]$Api = "https://pitaya-pro.onrender.com",
    [string]$Email
)

$script:fail = 0
function Result($ok, $name, $detail) {
    if ($ok) { Write-Host ("PASS  " + $name) -ForegroundColor Green }
    else { Write-Host ("FAIL  " + $name + "  -> " + $detail) -ForegroundColor Red; $script:fail++ }
}

function Call($method, $path, $body, $token) {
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

function Clean($r) { return ($r.Body -notmatch "\bat [A-Za-z_.]+\(|\.cs:line|Exception:|StackTrace|System\.|Npgsql") }
function Short($r) { return ("status " + $r.Status + " " + $r.Body.Substring(0, [Math]::Min(150, $r.Body.Length))) }
function Json($o) { return ($o | ConvertTo-Json) }

Write-Host "Demo walk-through on $Api (first request may take about a minute)`n"

# 0 health
$r = Call "GET" "/health" $null $null
Result ($r.Status -eq 200 -and $r.Body -match "Healthy") "Health is Healthy" (Short $r)

# 1 register (or use the given account)
if ($Email) {
    $sec = Read-Host "Password for $Email" -AsSecureString
    $pw = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec))
} else {
    $stamp = Get-Date -Format "yyyyMMddHHmmss"
    $Email = "pp052.$stamp@example.com"
    $pw = "Demo" + [Guid]::NewGuid().ToString("N").Substring(0, 10) + "aA1!"
    $reg = @{ email = $Email; password = $pw; confirmPassword = $pw; firstName = "PP052"; lastName = "Check" }
    $r = Call "POST" "/api/auth/register" (Json $reg) $null
    Result ($r.Status -eq 201 -and (Clean $r)) "1. Register a new user" (Short $r)
    $r = Call "POST" "/api/auth/register" (Json $reg) $null
    Result ($r.Status -eq 409 -and (Clean $r)) "   Registering the same email again gives a clean 409" (Short $r)
    $weak = @{ email = "weak.$stamp@example.com"; password = "abc"; confirmPassword = "abc"; firstName = "x"; lastName = "y" }
    $r = Call "POST" "/api/auth/register" (Json $weak) $null
    Result ($r.Status -eq 400 -and (Clean $r)) "   A weak password gives a clean 400" (Short $r)
}

# 2 login
$r = Call "POST" "/api/auth/login" (Json @{ email = $Email; password = $pw }) $null
$tok = $null; $ref = $null
if ($r.Status -eq 200) { $j = $r.Body | ConvertFrom-Json; $tok = $j.accessToken; $ref = $j.refreshToken }
Result ($r.Status -eq 200 -and $tok -and $ref) "2. Log in returns access and refresh tokens" (Short $r)
if (-not $tok) { Write-Host "`nCannot continue without a token."; exit 1 }

# 3 stay logged in: refresh, old token must not work again
$r = Call "POST" "/api/auth/refresh" (Json @{ refreshToken = $ref }) $null
$tok2 = $null; $ref2 = $null
if ($r.Status -eq 200) { $j = $r.Body | ConvertFrom-Json; $tok2 = $j.accessToken; $ref2 = $j.refreshToken }
Result ($r.Status -eq 200 -and $tok2 -and $ref2) "3. Refresh gives a new token pair (app reopen, still logged in)" (Short $r)
$r = Call "POST" "/api/auth/refresh" (Json @{ refreshToken = $ref }) $null
Result ($r.Status -eq 401 -and (Clean $r)) "   The old refresh token is rejected with a clean 401" (Short $r)
if ($tok2) { $tok = $tok2; $ref = $ref2 }
$r = Call "GET" "/api/index" $null $tok
Result ($r.Status -eq 200 -and (Clean $r)) "   /api/index works with the new token" (Short $r)

# 4 farm
$farmName = "PP052 Demo Farm " + (Get-Date -Format "HHmmss")
$farmBody = @{ farmName = $farmName; address = "12 Example Rd, Darwin NT"; latitude = -12.4634; longitude = 130.8456; region = "Darwin"; climateZone = "Tropical" }
$r = Call "POST" "/api/farms" (Json $farmBody) $tok
$farm = $null
if ($r.Status -eq 201) { $farm = $r.Body | ConvertFrom-Json }
Result ($r.Status -eq 201 -and $farm -and $farm.farmId) "4. Create a farm" (Short $r)
if (-not $farm) { Write-Host "`nCannot continue without a farm."; exit 1 }
$fid = $farm.farmId

$r = Call "POST" "/api/farms" (Json $farmBody) $tok
Result ($r.Status -eq 409 -and (Clean $r)) "   Duplicate farm name gives a clean 409" (Short $r)
$bad = @{ farmName = "PP052 bad lat"; latitude = 999 }
$r = Call "POST" "/api/farms" (Json $bad) $tok
Result ($r.Status -eq 400 -and (Clean $r)) "   Latitude 999 gives a clean 400" (Short $r)

# 5 two blocks
$blockA = @{ blockName = "Block A"; area = 0.25; growingSystem = "Open field"; trellisSystem = "Concrete posts"; irrigationSystem = "Drip"; soilType = "Loam"; mulchingType = "Organic"; notes = "Planted Jan 2025" }
$blockB = @{ blockName = "Block B"; area = 0.4; growingSystem = "Greenhouse"; soilType = "Sandy loam" }
$r = Call "POST" "/api/farms/$fid/blocks" (Json $blockA) $tok
$a = $null; if ($r.Status -eq 201) { $a = $r.Body | ConvertFrom-Json }
Result ($r.Status -eq 201 -and $a) "5. Add block A" (Short $r)
$r = Call "POST" "/api/farms/$fid/blocks" (Json $blockB) $tok
$b = $null; if ($r.Status -eq 201) { $b = $r.Body | ConvertFrom-Json }
Result ($r.Status -eq 201 -and $b) "   Add block B" (Short $r)
$r = Call "POST" "/api/farms/$fid/blocks" (Json $blockA) $tok
Result ($r.Status -eq 409 -and (Clean $r)) "   Duplicate block name gives a clean 409" (Short $r)

# 6 edit a block (PUT replaces the whole block, so send every field)
if ($a) {
    $edit = @{ blockName = "Block A"; area = 0.5; growingSystem = "Open field"; trellisSystem = "Concrete posts"; irrigationSystem = "Drip"; soilType = "Loam"; mulchingType = "Organic"; notes = "Edited during the demo walk" }
    $r = Call "PUT" ("/api/farms/$fid/blocks/" + $a.blockId) (Json $edit) $tok
    $u = $null; if ($r.Status -eq 200) { $u = $r.Body | ConvertFrom-Json }
    Result ($r.Status -eq 200 -and $u -and [double]$u.area -eq 0.5) "6. Edit block A (area now 0.5)" (Short $r)
}

# 7 show the saved rows
$r = Call "GET" "/api/farms/$fid/blocks" $null $tok
$blocks = @(); if ($r.Status -eq 200) { $parsed = $r.Body | ConvertFrom-Json; $blocks = @($parsed | ForEach-Object { $_ }) }
Result ($r.Status -eq 200 -and $blocks.Count -eq 2) "7. The farm shows both saved blocks" (Short $r)
if ($blocks.Count -eq 2) {
    $ea = $blocks | Where-Object { $_.blockName -eq "Block A" } | Select-Object -First 1
    Result ($ea -and [double]$ea.area -eq 0.5 -and $ea.notes -eq "Edited during the demo walk") "   The edit was saved" "block A did not keep the edit"
}
$r = Call "GET" "/api/farms" $null $tok
$list = @(); if ($r.Status -eq 200) { $parsed = $r.Body | ConvertFrom-Json; $list = @($parsed | ForEach-Object { $_ }) }
Result ($r.Status -eq 200 -and (@($list | Where-Object { $_.farmId -eq $fid }).Count -eq 1)) "   The farm is in the farms list" (Short $r)

# 8 edge cases that must not leak anything
$r = Call "GET" "/api/farms/$fid/blocks/99999999" $null $tok
Result ($r.Status -eq 404 -and (Clean $r)) "   Unknown block gives a clean 404" (Short $r)
$r = Call "GET" "/api/farms/99999999" $null $tok
Result ($r.Status -eq 404 -and (Clean $r)) "   Unknown farm gives a clean 404" (Short $r)
$r = Call "GET" "/api/farms/$fid" $null $null
Result ($r.Status -eq 401 -and (Clean $r)) "   No token gives a clean 401" (Short $r)
$r = Call "POST" "/api/farms" "{bad json" $tok
Result ($r.Status -ge 400 -and $r.Status -lt 500 -and (Clean $r)) "   Malformed JSON gives a clean 4xx" (Short $r)

# 9 clean up (deleting the farm also deletes its blocks)
$r = Call "DELETE" "/api/farms/$fid" $null $tok
Result ($r.Status -eq 204) "9. Delete the demo farm (and its blocks)" (Short $r)
$r = Call "GET" "/api/farms/$fid" $null $tok
Result ($r.Status -eq 404) "   The farm is gone" (Short $r)

# 10 log out
$r = Call "POST" "/api/auth/logout" (Json @{ refreshToken = $ref }) $null
Result ($r.Status -eq 200 -and (Clean $r)) "10. Log out" (Short $r)
$r = Call "POST" "/api/auth/refresh" (Json @{ refreshToken = $ref }) $null
Result ($r.Status -eq 401) "   The refresh token no longer works after logout" (Short $r)

Write-Host ""
if ($script:fail -eq 0) { Write-Host "Demo walk-through passed." -ForegroundColor Green } else { Write-Host ("$script:fail check(s) failed. Copy the FAIL lines to Claude.") -ForegroundColor Red }
