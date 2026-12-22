# 把本地开发副本同步到游戏 Modules\<ModId>（复制，不是目录联接），并带上最新 Debug 编译产物。
# 约定：根目录名 = 发布单元目录名 = SubModule.xml 的 <Id> = 程序集名。
param([string]$GameRoot = 'E:\SteamLibrary\steamapps\common\Mount & Blade II Bannerlord')

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

trap {
    Write-Host "错误：$_" -ForegroundColor Red
    Write-Host '按任意键退出...'
    try { [void]$Host.UI.RawUI.ReadKey('NoEcho,IncludeKeyDown') } catch {}
    exit 1
}

$root   = $PSScriptRoot
$modId  = Split-Path -Leaf $root
$unit   = Join-Path $root $modId
$sub    = Join-Path $unit 'SubModule.xml'
$dest   = Join-Path $GameRoot "Modules\$modId"
$marker = Join-Path $dest '.local-copy'

if (-not (Test-Path -LiteralPath $sub)) { throw "缺少 SubModule.xml：$sub" }
[xml]$xml = Get-Content -Raw -Encoding UTF8 -LiteralPath $sub
if ($xml.Module.Id.value -ne $modId) { throw "SubModule.xml 的 Id 与目录名 $modId 不一致" }

# 取最新的 Debug 产物；找不到就直接退出，不动已有副本
$debug = @(
    (Join-Path $unit "bin\x64\Debug\$modId.dll"),
    (Join-Path $unit "bin\Debug\$modId.dll")
) | Where-Object { Test-Path -LiteralPath $_ } | ForEach-Object { Get-Item -LiteralPath $_ }
$debug = @($debug | Sort-Object LastWriteTime -Descending) | Select-Object -First 1
if ($null -eq $debug) { throw "未找到 Debug 编译产物，请先在 Visual Studio 用 Debug 配置编译。" }

# 只接管带 .local-copy 标记的本地副本；其他已存在目录不擅自删除
if (Test-Path -LiteralPath $dest) {
    if (-not (Test-Path -LiteralPath $marker -PathType Leaf)) {
        throw "已存在非本地副本目录（若已在 Vortex 中安装该模组，请先卸载或禁用后再同步）：$dest"
    }
    Remove-Item -LiteralPath $dest -Recurse -Force
}

# 重建本地副本
New-Item -ItemType Directory -Force -Path $dest | Out-Null
New-Item -ItemType File -Path $marker -Force | Out-Null
Copy-Item -LiteralPath $sub -Destination (Join-Path $dest 'SubModule.xml')
foreach ($dir in @('ModuleData', 'GUI')) {
    $src = Join-Path $unit $dir
    if (Test-Path -LiteralPath $src) {
        Copy-Item -LiteralPath $src -Destination (Join-Path $dest $dir) -Recurse
    }
}
$destBin = Join-Path $dest 'bin\Win64_Shipping_Client'
New-Item -ItemType Directory -Force -Path $destBin | Out-Null
Copy-Item -LiteralPath $debug.FullName -Destination (Join-Path $destBin ($modId + '.dll'))

Write-Host "已同步本地副本：$dest（Debug：$($debug.FullName)，$($debug.LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss'))）"

Write-Host '按任意键退出...'
try { [void]$Host.UI.RawUI.ReadKey('NoEcho,IncludeKeyDown') } catch {}
