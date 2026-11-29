# Compiles the Unity client scripts (Assembly-CSharp) without opening Unity — AI-written dev tool, 2026-11-29.
#   Editor : same defines/references Unity uses in the editor
#   Player : UNITY_EDITOR defines and UnityEditor assemblies removed (approximates a player build)
# Needs: Unity 6000.4.6f1 installed, Assembly-CSharp.csproj generated once by Unity, perl (Git for Windows), .NET SDK.
# usage: powershell -File tools\client-check\run.ps1
$ErrorActionPreference = 'Stop'
$repo   = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$client = (Join-Path $repo 'Client\1_backup') -replace '\\', '/'
$work   = Join-Path $repo '.online-recovery\client-check'
New-Item -ItemType Directory -Force $work | Out-Null
$workFwd = $work -replace '\\', '/'
$perl = (Get-Command perl -ErrorAction SilentlyContinue).Source
if (-not $perl) {
    # Git for Windows ships perl next to git: <git root>\usr\bin\perl.exe
    $git = (Get-Command git -ErrorAction Stop).Source
    $gitRoot = Split-Path (Split-Path $git)          # ...\Git\cmd\git.exe -> ...\Git
    $perl = Join-Path $gitRoot 'usr\bin\perl.exe'
    if (-not (Test-Path $perl)) { throw "perl not found. Install Git for Windows or add perl to PATH." }
}

& $perl (Join-Path $PSScriptRoot 'make.pl') $client $workFwd | Out-Null
& $perl (Join-Path $PSScriptRoot 'sync.pl') $client "$workFwd/Client.csproj"
# editor-only scripts (Editor folders) = Assembly-CSharp-Editor, built against the runtime copy
& $perl (Join-Path $PSScriptRoot 'make.pl') $client $workFwd 'Assembly-CSharp-Editor.csproj' 'EditorScripts.csproj' | Out-Null
& $perl (Join-Path $PSScriptRoot 'sync.pl') $client "$workFwd/EditorScripts.csproj" editor

$xml = Get-Content "$work\Client.csproj" -Raw
$player = $xml -replace ';UNITY_EDITOR;UNITY_EDITOR_64;UNITY_EDITOR_WIN', ';'
$player = [regex]::Replace($player, '\s*<Reference Include="UnityEditor[^"]*">.*?</Reference>', '', 'Singleline')
$player = $player -replace '<OutputPath>[^<]*</OutputPath>', "<OutputPath>$workFwd/out-player/</OutputPath>"
$player = $player -replace '<BaseIntermediateOutputPath>[^<]*</BaseIntermediateOutputPath>', "<BaseIntermediateOutputPath>$workFwd/obj-player/</BaseIntermediateOutputPath>"
Set-Content "$work\Player.csproj" $player -NoNewline -Encoding utf8
'<configuration><packageSources><clear /></packageSources></configuration>' | Set-Content "$work\NuGet.Config" -Encoding utf8

$failed = $false
$names = @{ Client = 'Editor'; Player = 'Player'; EditorScripts = 'Editor-only scripts' }
foreach ($p in 'Client', 'Player', 'EditorScripts') {
    $out = dotnet build "$work\$p.csproj" --configfile "$work\NuGet.Config" --no-incremental -v q -clp:ErrorsOnly 2>&1
    $errors = $out | Select-String 'error CS'
    $name = $names[$p]
    if ($errors) { $failed = $true; "$name : FAIL"; $errors | Select-Object -First 15 | ForEach-Object { '  ' + $_.Line } }
    else { "$name : OK (0 errors)" }
}
if ($failed) { exit 1 }
