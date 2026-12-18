# 编译并打包「轻记便签」绿色便携版
# 用法： powershell -ExecutionPolicy Bypass -File build.ps1
$ErrorActionPreference = 'Stop'
$src = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $src
$assets = Join-Path $src 'assets'
$release = Join-Path $root 'release'
$stage = Join-Path $release '轻记便签'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path $csc)) { throw "找不到 .NET Framework 4.x 编译器：$csc" }

# 确保编译所需素材存在：图标缺少时调用 IconGen.cs 生成；欢迎插画以 Base64 文本随仓库保存，缺少时自动解码。
New-Item -ItemType Directory -Force -Path $assets | Out-Null
$ico = Join-Path $assets 'app.ico'
if (-not (Test-Path -LiteralPath $ico)) {
    Write-Host '生成应用图标 app.ico ...'
    $iconExe = Join-Path $env:TEMP 'QingJi_IconGen.exe'
    & $csc /nologo /target:exe /codepage:65001 ('/out:' + $iconExe) '/reference:System.Drawing.dll' (Join-Path $src 'tools\IconGen.cs')
    if ($LASTEXITCODE -ne 0) { throw '生成图标失败' }
    & $iconExe $assets
    if ($LASTEXITCODE -ne 0) { throw '生成图标失败' }
    Remove-Item -LiteralPath $iconExe -Force -ErrorAction SilentlyContinue
}
$welcomeJpg = Join-Path $assets 'welcome.jpg'
$welcomeB64 = Join-Path $assets 'welcome.jpg.b64'
if (-not (Test-Path -LiteralPath $welcomeJpg)) {
    if (-not (Test-Path -LiteralPath $welcomeB64)) { throw "缺少欢迎插画：$welcomeB64" }
    [IO.File]::WriteAllBytes($welcomeJpg, [Convert]::FromBase64String([IO.File]::ReadAllText($welcomeB64)))
}

New-Item -ItemType Directory -Force -Path $release | Out-Null
if (Test-Path $stage) { Remove-Item -Recurse -Force -LiteralPath $stage }
New-Item -ItemType Directory -Force -Path $stage | Out-Null

$files = @(
    'Native.cs',
    'Models.cs',
    'Sqlite.cs',
    'Theme.cs',
    'DataStore.cs',
    'BaseControls.cs',
    'Panels.cs',
    'MainForm.cs',
    'NoteForm.cs',
    'QuickCaptureForm.cs',
    'ImageViewerForm.cs',
    'QingAppContext.cs',
    'Program.cs'
) | ForEach-Object { Join-Path $src $_ }

$out = Join-Path $stage '轻记便签.exe'
$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/platform:anycpu',
    '/codepage:65001',
    ('/win32icon:' + (Join-Path $assets 'app.ico')),
    ('/win32manifest:' + (Join-Path $src 'app.manifest')),
    ('/resource:' + (Join-Path $assets 'welcome.jpg') + ',QingJi.welcome.jpg'),
    ('/resource:' + (Join-Path $assets 'app.ico') + ',QingJi.App.ico'),
    ('/out:' + $out),
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll'
) + $files

Write-Host '正在编译...'
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { throw "编译失败（退出码 $LASTEXITCODE）" }
Write-Host '编译成功。'

# 用 --seed-only 生成干净的初始 data.db 和 images/welcome
$p = Start-Process -FilePath $out -ArgumentList '--seed-only' -WorkingDirectory $stage -PassThru -Wait
if ($p.ExitCode -ne 0) { throw "初始化 data.db 失败（退出码 $($p.ExitCode)）" }
if (-not (Test-Path (Join-Path $stage 'data.db'))) { throw 'data.db 未生成' }
Write-Host '初始 data.db 与 images 已生成。'

# 打包 zip
$zip = Join-Path $release '轻记便签-绿色便携版.zip'
if (Test-Path $zip) { Remove-Item -Force -LiteralPath $zip }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $true, [System.Text.Encoding]::UTF8)
Write-Host "打包完成：$zip"

Get-ChildItem -Recurse -LiteralPath $stage | Select-Object FullName, Length | Format-Table -AutoSize
Get-Item -LiteralPath $zip | Select-Object FullName, Length | Format-Table -AutoSize