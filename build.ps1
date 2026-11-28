param([string]$Game = 'C:\Games\Alta\A Township Tale', [switch]$NoQuest)
$ErrorActionPreference = 'Stop'
$mgd  = Join-Path $Game 'A Township Tale_Data\Managed'
$ml   = Join-Path $Game 'MelonLoader\net35'
$csc  = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$out  = Join-Path $here 'build'
New-Item -ItemType Directory -Force $out | Out-Null
$refs = @(Get-ChildItem (Join-Path $mgd '*.dll') | ForEach-Object { "/r:$($_.FullName)" })
$refs += "/r:$(Join-Path $ml 'MelonLoader.dll')"
$refs += "/r:$(Join-Path $ml '0Harmony.dll')"
$src = @(Get-ChildItem (Join-Path $here 'src') -Filter '*.cs' | ForEach-Object { $_.FullName })
& $csc /target:library /nostdlib+ /noconfig /warn:1 /nologo "/out:$(Join-Path $out 'SpriggullVariants.dll')" $refs $src
if ($LASTEXITCODE -ne 0) { throw "csc failed ($LASTEXITCODE)" }
Get-Item (Join-Path $out 'SpriggullVariants.dll') | Select-Object Name, Length
if ($NoQuest) { return }
& dotnet build (Join-Path $here 'quest\SpriggullVariantsQuest.csproj') -c Release -o (Join-Path $out 'quest') -v q --nologo
if ($LASTEXITCODE -ne 0) { throw "quest build failed ($LASTEXITCODE)" }
Get-Item (Join-Path $out 'quest\SpriggullVariantsQuest.dll') | Select-Object Name, Length
