param([DateTimeOffset]$At = [DateTimeOffset]::UtcNow, [string[]]$Tags)
$ErrorActionPreference = 'Stop'
$central = [TimeZoneInfo]::ConvertTimeBySystemTimeZoneId($At, 'Central Standard Time')
$date = $central.ToString('yyyy.MM.dd', [Globalization.CultureInfo]::InvariantCulture)
if (!$PSBoundParameters.ContainsKey('Tags')) {
    $refs = @(git ls-remote --tags --refs origin "refs/tags/v$date.*")
    if ($LASTEXITCODE -ne 0) { throw 'Could not read release tags.' }
    $Tags = @($refs | ForEach-Object { ($_ -split 'refs/tags/')[-1] })
}
$next = 1
foreach ($tag in $Tags) {
    if ($tag -match ('^v' + [regex]::Escape($date) + '\.(\d{3})$')) {
        $next = [Math]::Max($next, [int]$Matches[1] + 1)
    }
}
if ($next -gt 999) { throw 'Daily release limit reached.' }
'{0}.{1:D3}' -f $date, $next
