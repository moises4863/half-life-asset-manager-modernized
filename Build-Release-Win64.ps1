param(
    [string]$PortableSource = (Join-Path $PSScriptRoot 'HLAM_Classic_Themes_Portable'),
    [string]$OutputDirectory = (Join-Path $PSScriptRoot ('release-win64-' + (Get-Date -Format 'yyyyMMdd-HHmmss')))
)
$ErrorActionPreference = 'Stop'
$src = (Resolve-Path $PortableSource).Path
if (-not (Test-Path (Join-Path $src 'HLAM.exe'))) { throw 'Build and deploy HLAM first.' }
if (Test-Path $OutputDirectory) { throw 'Use a new output directory to avoid overwriting an existing release.' }
New-Item -ItemType Directory $OutputDirectory | Out-Null
$out = (Resolve-Path $OutputDirectory).Path
$portable = Join-Path $out 'staging\portable'
$installed = Join-Path $out 'staging\installed'
New-Item -ItemType Directory $portable,$installed -Force | Out-Null
Get-ChildItem $src | Where-Object Name -NotIn @('HLAM-Log.txt','Half-Life Asset Manager.ini','dxcompiler.dll','dxil.dll','opengl32sw.dll') | Copy-Item -Destination $portable -Recurse
# Include the source repository notices in both Windows distributions.
New-Item -ItemType Directory (Join-Path $portable 'licenses') -Force | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'licenses\*') (Join-Path $portable 'licenses') -Recurse -Force
Copy-Item (Join-Path $PSScriptRoot 'THIRD-PARTY-RUNTIME.md') $portable -Force
Get-ChildItem $portable | Where-Object Name -ne 'HLAM.portable' | Copy-Item -Destination $installed -Recurse
if (-not (Test-Path (Join-Path $portable 'HLAM.portable'))) { New-Item -ItemType File (Join-Path $portable 'HLAM.portable') | Out-Null }
'Portable: extract all files and run HLAM.exe. Keep HLAM.portable, DLLs and plugins alongside the executable. See LICENSE.md and licenses/.' | Set-Content (Join-Path $portable 'README.txt')
'Installed: launch HLAM.exe or use its shortcut. See LICENSE.md and licenses/.' | Set-Content (Join-Path $installed 'README.txt')
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$code = (Resolve-Path (Join-Path $PSScriptRoot 'installer\windows\Setup.cs')).Path
$manifest = (Resolve-Path (Join-Path $PSScriptRoot 'installer\windows\admin.manifest')).Path
$icon = (Resolve-Path (Join-Path $PSScriptRoot 'src\hlam\hlam.ico')).Path
$refs = @('/r:System.dll','/r:System.Core.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:Microsoft.CSharp.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll')
& $csc /nologo /target:winexe /platform:x64 /optimize+ /define:UNINSTALLER "/win32manifest:$manifest" "/out:$installed\Uninstall.exe" "/win32icon:$icon" @refs $code
if ($LASTEXITCODE -ne 0) { throw 'Uninstaller compilation failed' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = Join-Path $out 'HLAM-Qt6-x64-Portable.zip'
$payload = Join-Path $out 'staging\payload.zip'
[IO.Compression.ZipFile]::CreateFromDirectory($portable,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
[IO.Compression.ZipFile]::CreateFromDirectory($installed,$payload,[IO.Compression.CompressionLevel]::Optimal,$false)
$setup = Join-Path $out 'HLAM-Qt6-x64-Setup.exe'
# Check the exact packaged payload using the same installer code, but without elevation.
$verifier = Join-Path $out 'staging\verify-payload.exe'
& $csc /nologo /target:winexe /platform:x64 /optimize+ "/out:$verifier" "/win32icon:$icon" "/resource:$payload,HLAM.Payload" @refs $code
if ($LASTEXITCODE -ne 0) { throw 'Verifier compilation failed' }
$verify = Start-Process -FilePath $verifier -ArgumentList '--verify' -WindowStyle Hidden -PassThru -Wait
if ($verify.ExitCode -ne 0) { throw 'Setup payload verification failed' }
& $csc /nologo /target:winexe /platform:x64 /optimize+ "/win32manifest:$manifest" "/out:$setup" "/win32icon:$icon" "/resource:$payload,HLAM.Payload" @refs $code
if ($LASTEXITCODE -ne 0) { throw 'Setup compilation failed' }
Get-FileHash $zip,$setup | Format-List Hash,Path
