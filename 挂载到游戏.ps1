# 把本模组以目录联接挂到游戏 Modules\<ModId>，并同步最新的 Debug 编译产物。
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

$root  = $PSScriptRoot
$modId = Split-Path -Leaf $root
$unit  = Join-Path $root $modId
$sub   = Join-Path $unit 'SubModule.xml'
$link  = Join-Path $GameRoot "Modules\$modId"

if (-not (Test-Path -LiteralPath $sub)) { throw "缺少 SubModule.xml：$sub" }
[xml]$xml = Get-Content -Raw -Encoding UTF8 -LiteralPath $sub
if ($xml.Module.Id.value -ne $modId) { throw "SubModule.xml 的 Id 与目录名 $modId 不一致" }

# 处理 Modules\<ModId>：只接管联接；真实文件夹请自行处理
if (Test-Path -LiteralPath $link) {
    $item = Get-Item -LiteralPath $link -Force
    if (-not $item.LinkType) { throw "已存在同名非联接文件/文件夹，请先自行处理：$link" }
    if (([string]@($item.Target)[0]).TrimEnd('\') -ieq $unit.TrimEnd('\')) {
        Write-Host "已挂载：$link"
    }
    else {
        [IO.Directory]::Delete($link, $false)
        New-Item -ItemType Junction -Path $link -Target $unit | Out-Null
        Write-Host "已替换联接：$link -> $unit"
    }
}
else {
    New-Item -ItemType Junction -Path $link -Target $unit | Out-Null
    Write-Host "挂载完成：$link -> $unit"
}

# 取最新的 Debug 产物并同步到游戏加载路径
$debug = @(
    (Join-Path $unit "bin\x64\Debug\$modId.dll"),
    (Join-Path $unit "bin\Debug\$modId.dll")
) | Where-Object { Test-Path -LiteralPath $_ } | ForEach-Object { Get-Item -LiteralPath $_ }
$debug = @($debug | Sort-Object LastWriteTime -Descending) | Select-Object -First 1
if ($null -eq $debug) { throw "未找到 Debug 编译产物，请先在 Visual Studio 用 Debug 配置编译。" }

$staged = Join-Path $unit "bin\Win64_Shipping_Client\$modId.dll"
New-Item -ItemType Directory -Force -Path (Split-Path $staged) | Out-Null
Copy-Item -LiteralPath $debug.FullName -Destination $staged -Force
Write-Host "已同步 Debug：$($debug.FullName)（$($debug.LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss'))）"

Write-Host '按任意键退出...'
try { [void]$Host.UI.RawUI.ReadKey('NoEcho,IncludeKeyDown') } catch {}
