$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$work = Join-Path $repo '.online-recovery/packetqueue'
$server = Join-Path $repo 'Server/01Server/Server'
$bin = Join-Path $server 'bin/Debug/net7.0'
$referenceRoot = Join-Path $env:USERPROFILE '.nuget/packages/microsoft.netcore.app.ref/7.0.20/ref/net7.0'
$dotnetRoot = Split-Path (Get-Command dotnet).Source
$sdk = ((dotnet --list-sdks | Select-Object -Last 1) -split ' ')[0]
$compiler = Join-Path $dotnetRoot "sdk/$sdk/Roslyn/bincore/csc.dll"
$original = Get-Content -LiteralPath (Join-Path $server 'script/ClientSession.cs') -Raw
$needle = 'PacketManager.Instance.OnRecvPacket(this, buffer);'
if (!$original.Contains($needle)) { throw 'Production dispatch changed; re-review experiment before running.' }
foreach ($variant in @('direct','global','session')) {
    $output = Join-Path $work $variant
    New-Item -ItemType Directory -Path $output -Force | Out-Null
    $source = $original
    if ($variant -ne 'direct') {
        $static = if ($variant -eq 'global') { 'static ' } else { '' }
        # Insert the field after the class opening, without changing any production file.
        $source = [regex]::Replace($source, '(class ClientSession : PacketSession\s*\{)', ('$1' + [Environment]::NewLine + '    ' + $static + 'readonly Server.script.PacketQueue ExperimentQueue = new Server.script.PacketQueue();'), 1)
        $replacement = @'
PacketManager.Instance.OnRecvPacket(this, buffer, (session, packet) =>
            ExperimentQueue.Push(() =>
            {
                try { PacketManager.Instance.HandlePacket(session, packet); }
                catch (Exception exception)
                {
                    Console.WriteLine("Request failed: " + exception.GetType().Name + ": " + exception.Message);
                    var error = new S_ErrorPacket { Error = "Server account request failed; check server log." };
                    session.Send(error.Write());
                }
            }));
'@
        $source = $source.Replace($needle, $replacement)
    }
    $sessionFile = Join-Path $output 'ClientSession.cs'
    $source | Set-Content -LiteralPath $sessionFile -Encoding UTF8
    $sources = Get-ChildItem -LiteralPath (Join-Path $server 'script') -Recurse -Filter '*.cs' |
        Where-Object Name -ne 'ClientSession.cs' | ForEach-Object FullName
    $sources += $sessionFile
    $sources += Join-Path $PSScriptRoot 'BenchmarkEntry.cs'
    $arguments = @('-nostdlib+','-target:exe','-main:BenchmarkEntry',('-out:"' + (Join-Path $output 'Benchmark.dll') + '"'))
    $arguments += Get-ChildItem -LiteralPath $referenceRoot -Filter '*.dll' | ForEach-Object { '-r:"' + $_.FullName + '"' }
    $arguments += @('ServerCore.dll','MySqlConnector.dll','Newtonsoft.Json.dll') | ForEach-Object { '-r:"' + (Join-Path $bin $_) + '"' }
    $arguments += $sources | ForEach-Object { '"' + $_ + '"' }
    $response = Join-Path $output 'build.rsp'
    $arguments | Set-Content -LiteralPath $response -Encoding UTF8
    dotnet $compiler -noconfig "@$response"
    if ($LASTEXITCODE -ne 0) { throw "Variant compilation failed: $variant" }
    Get-ChildItem -LiteralPath $bin -Filter '*.dll' | Copy-Item -Destination $output -Force
    Copy-Item -LiteralPath (Join-Path $bin 'Server.runtimeconfig.json') -Destination (Join-Path $output 'Benchmark.runtimeconfig.json') -Force
    Copy-Item -LiteralPath (Join-Path $bin 'Server.deps.json') -Destination (Join-Path $output 'Benchmark.deps.json') -Force
    Write-Output "BUILT $variant (production source files unchanged)"
}
