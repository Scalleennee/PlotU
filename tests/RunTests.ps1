$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$cc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$temp = Join-Path $env:TEMP ("PlotU_test_" + [Guid]::NewGuid().ToString("N"))
New-Item $temp -ItemType Directory | Out-Null
& $cc /nologo /target:exe /out:"$temp\Tests.exe" "$root\src\Frames.cs" "$root\src\Pdf.cs" "$PSScriptRoot\Tests.cs"
if ($LASTEXITCODE -ne 0) { throw "Compilation failed" }
& "$temp\Tests.exe" $temp
if ($LASTEXITCODE -ne 0) { throw "Tests failed" }
Write-Host "Test outputs: $temp"

