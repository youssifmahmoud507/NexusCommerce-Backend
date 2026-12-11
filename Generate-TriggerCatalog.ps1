<#
Generates the TriggerCatalog entries from the SQL package.
Usage:  .\tools\Generate-TriggerCatalog.ps1 -SqlDirectory "C:\path\to\pkg\sql"
Paste the printed lines between BEGIN GENERATED / END GENERATED in TriggerCatalog.cs.
The plan expects exactly 40 triggers; the count is printed at the end.
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$SqlDirectory
)

$files = @("20_triggers_integrity.sql", "21_triggers_lifecycle.sql")
$pattern = '(?i)CREATE\s+(?:OR\s+ALTER\s+)?TRIGGER\s+\[?dbo\]?\.\[?(\w+)\]?\s+ON\s+\[?dbo\]?\.\[?(\w+)\]?'
$entries = @()

foreach ($file in $files) {
    $path = Join-Path $SqlDirectory $file
    if (-not (Test-Path $path)) {
        Write-Error "Missing file: $path"
        exit 1
    }

    $text = Get-Content -Raw -Path $path
    foreach ($match in [regex]::Matches($text, $pattern)) {
        $entries += [pscustomobject]@{ Table = $match.Groups[2].Value; Trigger = $match.Groups[1].Value }
    }
}

$entries | Sort-Object Table, Trigger | ForEach-Object {
    '        new("{0}", "{1}"),' -f $_.Table, $_.Trigger
}

Write-Host ("Triggers found: {0} (expected 40)" -f $entries.Count)
