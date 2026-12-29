<#
.SYNOPSIS
Writes the SHA-256 of a setup into the notes of its GitHub release.

.DESCRIPTION
Replaces the hash in the line "SHA-256 of <setup name>: <hash>" and keeps the rest of the notes; adds the
line when the notes have none. The CI release job runs it after it has uploaded its own build of the setup.
Needs gh, logged in or with GH_TOKEN set.
#>
param(
    [Parameter(Mandatory)][string]$Tag,
    [Parameter(Mandatory)][string]$Setup
)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8  # gh writes UTF-8; Windows PowerShell reads the console code page

$name = Split-Path -Leaf $Setup
$hash = (Get-FileHash -Algorithm SHA256 $Setup).Hash.ToLowerInvariant()

$lines = gh release view $Tag --json body --jq .body
if ($LASTEXITCODE -ne 0) { throw "gh release view $Tag failed with exit code $LASTEXITCODE" }
$notes = ($lines -join "`n").TrimEnd()

$hashLine = "SHA-256 of ${name}: $hash"
$pattern = "SHA-256 of $([regex]::Escape($name)): [0-9a-f]{64}"
if ($notes -match $pattern) {
    $notes = $notes -replace $pattern, $hashLine
} else {
    $notes = "$notes`n`n$hashLine"
}

$file = [System.IO.Path]::GetTempFileName()
try {
    [System.IO.File]::WriteAllText($file, $notes)  # UTF-8 without a byte order mark
    gh release edit $Tag --notes-file $file
    if ($LASTEXITCODE -ne 0) { throw "gh release edit $Tag failed with exit code $LASTEXITCODE" }
} finally {
    Remove-Item $file
}
Write-Host "$Tag notes: $hashLine"
