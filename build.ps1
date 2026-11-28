param([string]$OutputDirectory='dist-combat-next')
$ErrorActionPreference='Stop'
$projectRoot=$PSScriptRoot
$env:TEMP=Join-Path $projectRoot 'build'
New-Item -ItemType Directory -Force -Path $env:TEMP | Out-Null
$env:TMP=$env:TEMP
$output=Join-Path $projectRoot $OutputDirectory
New-Item -ItemType Directory -Path $output -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $projectRoot 'runtime\resources') -Destination $output -Recurse -Force
Get-ChildItem -LiteralPath (Join-Path $projectRoot 'runtime') -File | Where-Object Extension -ne '.exe' | Copy-Item -Destination $output -Force
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf=Join-Path $fx 'WPF'
$references=@('System.dll','System.Core.dll','System.Xaml.dll',(Join-Path $wpf 'WindowsBase.dll'),(Join-Path $wpf 'PresentationCore.dll'),(Join-Path $wpf 'PresentationFramework.dll'))
$compiler=Join-Path $fx 'csc.exe'
$sources=Get-ChildItem -LiteralPath (Join-Path $projectRoot 'src') -Filter '*.cs' | ForEach-Object {$_.FullName}
$arguments=@('/nologo','/target:winexe','/platform:x64','/optimize+','/debug:pdbonly',('/win32manifest:'+(Join-Path $projectRoot 'app.manifest')),('/out:'+(Join-Path $output 'PhantomBladeZeroTrainer.exe')))
foreach($reference in $references){$arguments+=('/reference:'+$reference)}
& $compiler $arguments $sources
if($LASTEXITCODE -ne 0){throw 'Trainer build failed'}
Write-Output ('Built '+(Join-Path $output 'PhantomBladeZeroTrainer.exe'))
