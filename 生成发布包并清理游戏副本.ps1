# 发布专用：自动以 Release|x64 编译并生成发布 zip，随后清理游戏内的本地副本。
# 清理本地副本可避免之后用 Vortex 安装发布包时与它混合。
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
$proj   = Join-Path $unit ($modId + '.csproj')
$sub    = Join-Path $unit 'SubModule.xml'
$out    = Join-Path $root ($modId + '.zip')
$dest   = Join-Path $GameRoot "Modules\$modId"

if (-not (Test-Path -LiteralPath $sub)) { throw "缺少 SubModule.xml：$sub" }
if (-not (Test-Path -LiteralPath $proj)) { throw "缺少项目文件：$proj" }

# 编译 Release|x64：优先 VS 的 MSBuild，找不到则用 dotnet
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = $null
if (Test-Path -LiteralPath $vswhere) {
    $msbuild = @(& $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\amd64\MSBuild.exe' 2>$null) | Select-Object -First 1
}
if ($msbuild) {
    & $msbuild $proj /nologo /t:Build /p:Configuration=Release /p:Platform=x64 /v:minimal
}
else {
    & dotnet build $proj -c Release -p:Platform=x64 --nologo -v minimal
}
if ($LASTEXITCODE -ne 0) { throw "编译失败（退出码 $LASTEXITCODE）" }

# 组装发布单元并打包
$dll = Join-Path $unit "bin\x64\Release\$modId.dll"
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('publish_' + $modId + '_' + (Get-Date -Format 'yyyyMMdd_HHmmss'))
$stage = Join-Path $tmp $modId
try {
    $stageBin = Join-Path $stage 'bin\Win64_Shipping_Client'
    New-Item -ItemType Directory -Force -Path $stageBin | Out-Null
    Copy-Item -LiteralPath $sub -Destination (Join-Path $stage 'SubModule.xml')
    Copy-Item -LiteralPath $dll -Destination (Join-Path $stageBin ($modId + '.dll'))
    $moduleData = Join-Path $unit 'ModuleData'
    if (Test-Path -LiteralPath $moduleData) {
        Copy-Item -LiteralPath $moduleData -Destination (Join-Path $stage 'ModuleData') -Recurse
    }
    Compress-Archive -Path $stage -DestinationPath $out -CompressionLevel Optimal -Force
    Write-Host "发布包已生成：$out（$((Get-Item -LiteralPath $out).Length) 字节）"
}
finally {
    if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force }
}

# 清理游戏内的本地副本：只删除带 .local-copy 标记的副本目录，其他情况不处理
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
    Write-Host "无需清理：游戏内没有本地副本。"
}

Write-Host '按任意键退出...'
try { [void]$Host.UI.RawUI.ReadKey('NoEcho,IncludeKeyDown') } catch {}
