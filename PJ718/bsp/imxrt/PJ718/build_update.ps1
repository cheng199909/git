# build_update.ps1
# 718 固件发布：Keil 编译 -> 加密(XOR 0xCB + CRC16-Modbus) -> DebugInFlash\update.bin
# 用法:  powershell -ExecutionPolicy Bypass -File .\build_update.ps1          (增量编译)
#        powershell -ExecutionPolicy Bypass -File .\build_update.ps1 -Rebuild  (全量重编)

param(
    [switch]$Rebuild
)

$ErrorActionPreference = 'Stop'
$Root = $PSScriptRoot
$Uv4 = 'D:\Keil_v5\UV4\UV4.exe'
$Proj = Join-Path $Root 'project.uvprojx'
$Log = Join-Path $Root ("build_update_" + (Get-Date -Format 'yyyyMMdd_HHmmss') + ".log")
$BinDir = Join-Path $Root 'DebugInFlash'
$PjBin = Join-Path $BinDir 'PJ718.bin'
$UpBin = Join-Path $BinDir 'update.bin'
$XorKey = 0xCB

if (-not (Test-Path $Uv4)) { throw "未找到 Keil: $Uv4" }
if (-not (Test-Path $Proj)) { throw "未找到工程: $Proj" }

# After Build 里用了裸 fromelf，需保证 ARMCC bin 在 PATH 中
$ArmccBin = 'D:\Keil_v5\ARM\ARMCC\bin'
if ((Test-Path $ArmccBin) -and ($env:Path -notmatch [regex]::Escape($ArmccBin))) {
    $env:Path = $ArmccBin + ';' + $env:Path
}

# ---------- 1) 编译 ----------
Write-Host "==> Keil 编译开始 $(Get-Date -Format 'HH:mm:ss')"
if ($Rebuild) {
    & $Uv4 -r $Proj -o $Log
}
else {
    & $Uv4 -b $Proj -o $Log
}

if (-not (Test-Path $PjBin)) { throw "编译未生成 PJ718.bin，请检查 $Log" }
$LogDeadline = (Get-Date).AddSeconds(600)
do {
    Start-Sleep -Seconds 2
    $LogText = if (Test-Path $Log) { Get-Content -Raw $Log -ErrorAction SilentlyContinue } else { $null }
} while (([string]::IsNullOrWhiteSpace($LogText) -or $LogText -notmatch 'Build Time Elapsed') -and (Get-Date) -lt $LogDeadline)
if ([string]::IsNullOrWhiteSpace($LogText) -or $LogText -notmatch 'Build Time Elapsed') {
    throw "构建未在 600 秒内完成，请检查 $Log"
}
$ErrMatch = [regex]::Match($LogText, '([0-9]+) Error\(s\)')
if (-not $ErrMatch.Success -or $ErrMatch.Groups[1].Value -ne '0') {
    throw "编译存在错误，请检查 $Log"
}
Write-Host "==> 编译通过，0 Error(s)。产物: $PjBin"

# ---------- 2) 加密 ----------
$Plain = [System.IO.File]::ReadAllBytes($PjBin)

# CRC16-Modbus 查表
$Table = New-Object 'System.UInt16[]' 256
for ($i = 0; $i -lt 256; $i++) {
    $c = $i
    for ($k = 0; $k -lt 8; $k++) {
        if (($c -band 1) -ne 0) { $c = (($c -shr 1) -bxor 0xA001) -band 0xFFFF }
        else { $c = ($c -shr 1) -band 0xFFFF }
    }
    $Table[$i] = $c
}

function Get-ModbusCrc16([byte[]]$Data) {
    $crc = [uint16]0xFFFF
    foreach ($b in $Data) {
        $crc = [uint16](($crc -shr 8) -bxor $Table[($crc -bxor $b) -band 0xFF])
    }
    return $crc
}

Write-Host "==> 加密中: 整包 XOR 0xCB + CRC16-Modbus ..."
$Body = New-Object 'System.Byte[]' $Plain.Length
for ($i = 0; $i -lt $Plain.Length; $i++) {
    $Body[$i] = $Plain[$i] -bxor $XorKey
}
$Crc = Get-ModbusCrc16 $Body
$Out = New-Object 'System.Byte[]' ($Plain.Length + 2)
[System.Array]::Copy($Body, 0, $Out, 0, $Plain.Length)
$Out[$Out.Length - 2] = [byte]($Crc -band 0xFF)
$Out[$Out.Length - 1] = [byte](($Crc -shr 8) -band 0xFF)
[System.IO.File]::WriteAllBytes($UpBin, $Out)

# ---------- 3) 校验 ----------
$Verify = [System.IO.File]::ReadAllBytes($UpBin)
$VBody = New-Object 'System.Byte[]' ($Verify.Length - 2)
[System.Array]::Copy($Verify, 0, $VBody, 0, $VBody.Length)
$Vcrc = Get-ModbusCrc16 $VBody
$TailLo = [byte]($Vcrc -band 0xFF)
$TailHi = [byte](($Vcrc -shr 8) -band 0xFF)
$TailOk = ($Verify[$Verify.Length - 2] -eq $TailLo) -and ($Verify[$Verify.Length - 1] -eq $TailHi)
$Back = New-Object 'System.Byte[]' $VBody.Length
for ($i = 0; $i -lt $VBody.Length; $i++) {
    $Back[$i] = $VBody[$i] -bxor $XorKey
}
$Same = [System.Linq.Enumerable]::SequenceEqual([byte[]]$Back, [byte[]]$Plain)
if (-not $TailOk -or -not $Same) {
    throw "update.bin 校验失败 (crc=$('{0:X4}' -f $Vcrc) tailOk=$TailOk same=$Same)"
}

Write-Host "==> 完成: $UpBin"
Write-Host "    大小: $((Get-Item $UpBin).Length) 字节  CRC16: $('{0:X4}' -f $Crc)  回读校验: $Same"
