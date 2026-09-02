$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src  = Join-Path $root '_docx_build'
$utf8 = [System.Text.Encoding]::UTF8
$cnPart = $utf8.GetString([byte[]](0xE4,0xBB,0xA3,0xE7,0xA0,0x81,0xE7,0x89,0x88,0xE6,0x9C,0xAC,0xE8,0xAF,0xB4,0xE6,0x98,0x8E))
$name = 'PJ718_' + $cnPart + '_V1.1.1-R20260821.docx'
$dst  = Join-Path $root $name
$desk = Join-Path ([Environment]::GetFolderPath('Desktop')) $name

if (Test-Path -LiteralPath $dst)  { Remove-Item -LiteralPath $dst  -Force }
if (Test-Path -LiteralPath $desk) { Remove-Item -LiteralPath $desk -Force }

[System.IO.Compression.ZipFile]::CreateFromDirectory($src, $dst, [System.IO.Compression.CompressionLevel]::Optimal, $false)
Copy-Item -LiteralPath $dst -Destination $desk -Force

Write-Host ("OK " + $dst)
Write-Host ("OK " + $desk)
Write-Host ("SIZE " + (Get-Item -LiteralPath $dst).Length)
