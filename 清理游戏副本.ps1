# 仅清理游戏内的本地副本目录（带 .local-copy 标记），不编译、不打包、不触碰开发目录。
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
$dest  = Join-Path $GameRoot "Modules\$modId"

if (Test-Path -LiteralPath $dest) {
    if (Test-Path -LiteralPath (Join-Path $dest '.local-copy') -PathType Leaf) {
        Remove-Item -LiteralPath $dest -Recurse -Force
        Write-Host "已清理游戏内本地副本：$dest"
    }
    else {
        Write-Host "未清理：$dest 不是本地同步副本（可能是 Vortex 部署），已跳过。" -ForegroundColor Yellow
    }
}
else {
    Write-Host '无需清理：游戏内没有本地副本。'
}

Write-Host '按任意键退出...'
try { [void]$Host.UI.RawUI.ReadKey('NoEcho,IncludeKeyDown') } catch {}
