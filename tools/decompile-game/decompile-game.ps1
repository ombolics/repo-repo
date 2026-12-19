<#
.SYNOPSIS
  Decompiles the installed R.E.P.O. game code into .game-src/ (git-ignored) for reading and mapping.

.DESCRIPTION
  Local reference only: the output is copyrighted game code and must never be committed (see AGENTS.md section 7).
  Write what you learn in your own words under docs/game/.

  Uses ilspycmd if it is on PATH (dotnet tool install -g ilspycmd). Otherwise it builds a tiny exporter
  (Export.cs) with the csc.exe that ships with Windows against the ICSharpCode.Decompiler.dll of an installed ILSpy,
  and runs it on the installed .NET runtime (no .NET SDK needed).

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File tools\decompile-game\decompile-game.ps1 -GameDir 'D:\SteamLibrary\steamapps\common\REPO'
#>
param(
    [string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\REPO',
    [string]$ILSpyDir = "$env:LOCALAPPDATA\Programs\ILSpy",
    [string[]]$Assemblies = @('Assembly-CSharp', 'Assembly-CSharp-firstpass')
)
$ErrorActionPreference = 'Stop'

$repo = Resolve-Path "$PSScriptRoot\..\.."
$out = Join-Path $repo '.game-src'
$managed = Join-Path $GameDir 'REPO_Data\Managed'
if (-not (Test-Path "$managed\Assembly-CSharp.dll")) { throw "Assembly-CSharp.dll not found under $managed (pass -GameDir)" }

if (Test-Path $out) { Remove-Item $out -Recurse -Force -Confirm:$false }
New-Item -ItemType Directory -Force $out | Out-Null

$ilspycmd = Get-Command ilspycmd -ErrorAction SilentlyContinue
if ($ilspycmd) {
    $decompilerVersion = (& ilspycmd --version | Select-Object -First 1)
    foreach ($name in $Assemblies) {
        & ilspycmd -p -o (Join-Path $out $name) (Join-Path $managed "$name.dll")
        if ($LASTEXITCODE -ne 0) { throw "ilspycmd failed for $name" }
    }
}
else {
    $decompiler = Join-Path $ILSpyDir 'ICSharpCode.Decompiler.dll'
    if (-not (Test-Path $decompiler)) { throw "Neither ilspycmd nor $decompiler found. Install ILSpy or ilspycmd." }
    $dotnet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
    $runtime = Get-ChildItem (Join-Path $env:ProgramFiles 'dotnet\shared\Microsoft.NETCore.App') -Directory |
        Sort-Object { [version]($_.Name -replace '-.*', '') } | Select-Object -Last 1
    if (-not $runtime) { throw 'No .NET runtime found under Program Files\dotnet.' }

    $build = Join-Path $env:TEMP 'repo-decompile-game'
    if (Test-Path $build) { Remove-Item $build -Recurse -Force -Confirm:$false }
    New-Item -ItemType Directory -Force "$build\refs" | Out-Null
    $refNames = 'System.Runtime', 'System.Private.CoreLib', 'System.Reflection.Metadata', 'System.Collections.Immutable',
        'netstandard', 'System.Console', 'System.IO.FileSystem', 'System.Collections', 'System.ObjectModel',
        'System.ComponentModel', 'System.ComponentModel.Primitives', 'System.Runtime.Extensions', 'System.Linq'
    foreach ($n in $refNames) { Copy-Item (Join-Path $runtime.FullName "$n.dll") "$build\refs" }
    Copy-Item $decompiler "$build\refs"
    Copy-Item $decompiler $build
    $refs = Get-ChildItem "$build\refs\*.dll" | ForEach-Object { "-r:$($_.FullName)" }
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $csc -nologo -nostdlib -noconfig -nowarn:1701 @refs "-out:$build\Export.dll" -target:exe "$PSScriptRoot\Export.cs"
    if ($LASTEXITCODE -ne 0) { throw 'compiling Export.cs failed' }
    $major = $runtime.Name.Split('.')[0]
    Set-Content -Encoding ascii "$build\Export.runtimeconfig.json" ('{ "runtimeOptions": { "tfm": "net' + $major + '.0", "rollForward": "major", "framework": { "name": "Microsoft.NETCore.App", "version": "' + $major + '.0.0" } } }')
    foreach ($name in $Assemblies) {
        & $dotnet exec --runtimeconfig "$build\Export.runtimeconfig.json" "$build\Export.dll" (Join-Path $managed "$name.dll") (Join-Path $out $name)
        if ($LASTEXITCODE -ne 0) { throw "export failed for $name" }
    }
    $decompilerVersion = 'ICSharpCode.Decompiler ' + [Reflection.AssemblyName]::GetAssemblyName($decompiler).Version
}

$manifest = Join-Path (Split-Path $GameDir -Parent | Split-Path -Parent) 'appmanifest_3241660.acf'
$buildId = if (Test-Path $manifest) { (Select-String -Path $manifest -Pattern '"buildid"\s+"(\d+)"').Matches[0].Groups[1].Value } else { 'unknown' }
@(
    'Decompiled R.E.P.O. game code - LOCAL REFERENCE ONLY, never commit (git-ignored).'
    "Steam app 3241660, buildid $buildId"
    "Source: $managed"
    "Assemblies: $($Assemblies -join ', ')"
    "Decompiler: $decompilerVersion"
    "Exported: $(Get-Date -Format yyyy-MM-dd)"
    'Game version: see "VERSION: vX.Y.Z" in Player.log, or the "Version - RELEASE" asset (docs/game/README.md).'
) | Set-Content -Encoding utf8 (Join-Path $out 'SOURCE.txt')
Write-Host "Decompiled into $out (buildid $buildId)"
