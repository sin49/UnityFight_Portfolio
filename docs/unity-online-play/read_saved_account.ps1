param([Parameter(Mandatory=$true)][string]$Uid)
$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$server = Join-Path $repo '.online-recovery/unity-play-20261020/server'
$output = Join-Path $repo '.online-recovery/unity-play-20261020/db-check'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$refs = Join-Path $env:USERPROFILE '.nuget/packages/microsoft.netcore.app.ref/7.0.20/ref/net7.0'
$dotnetRoot = Split-Path (Get-Command dotnet).Source
$sdk = ((dotnet --list-sdks | Select-Object -Last 1) -split ' ')[0]
$compiler = Join-Path $dotnetRoot "sdk/$sdk/Roslyn/bincore/csc.dll"
$arguments = @('-nostdlib+','-target:exe',('-out:"' + (Join-Path $output 'ReadSavedAccount.dll') + '"'))
$arguments += Get-ChildItem -LiteralPath $refs -Filter '*.dll' | ForEach-Object { '-r:"' + $_.FullName + '"' }
$arguments += @('Server.dll','MySqlConnector.dll','Newtonsoft.Json.dll') | ForEach-Object { '-r:"' + (Join-Path $server $_) + '"' }
$arguments += '"' + (Join-Path $PSScriptRoot 'read_saved_account.cs') + '"'
$response = Join-Path $output 'build.rsp'
$arguments | Set-Content -LiteralPath $response -Encoding UTF8
dotnet $compiler -noconfig "@$response"
if ($LASTEXITCODE -ne 0) { throw 'DB verifier compile failed' }
Get-ChildItem -LiteralPath $server -Filter '*.dll' | Copy-Item -Destination $output -Force
Copy-Item (Join-Path $server 'Server.runtimeconfig.json') (Join-Path $output 'ReadSavedAccount.runtimeconfig.json') -Force
Copy-Item (Join-Path $server 'Server.deps.json') (Join-Path $output 'ReadSavedAccount.deps.json') -Force
dotnet (Join-Path $output 'ReadSavedAccount.dll') $Uid
if ($LASTEXITCODE -ne 0) { throw 'Stored progress verification failed' }
