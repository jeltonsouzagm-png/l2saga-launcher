[CmdletBinding()]
param([switch]$SkipInstaller)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $project='src/Saga.Launcher/Saga.Launcher.csproj'
    $temp=Join-Path $PSScriptRoot ('build-output/' + [guid]::NewGuid().ToString('N'))
    $output=Join-Path $temp 'build'
    New-Item -ItemType Directory -Path $temp | Out-Null
    $compiler=Join-Path $env:windir 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    & $compiler /nologo /target:exe /optimize+ "/out:$temp\Artwork.exe" /reference:System.Drawing.dll "$PSScriptRoot\ci\Artwork.cs"
    if ($LASTEXITCODE) {throw 'Could not compile the artwork generator.'}
    & "$temp/Artwork.exe" "$PSScriptRoot/src/Saga.Launcher/Assets" "$PSScriptRoot/installer/assets"
    if ($LASTEXITCODE) {throw 'Artwork generation failed.'}
    & dotnet restore $project --locked-mode --configfile NuGet.Config
    if ($LASTEXITCODE) {throw 'Locked restore failed.'}
    & dotnet build $project -c Release -f net461 -o $output --no-restore -p:ContinuousIntegrationBuild=true
    if ($LASTEXITCODE) {throw 'Build failed.'}
    $publish=Join-Path $PSScriptRoot 'publish'
    New-Item -ItemType Directory -Force -Path $publish | Out-Null
    foreach($name in (Get-Content ./ci/runtime.txt)){
        Copy-Item -LiteralPath (Join-Path $output $name) -Destination $publish -Force
    }
    & ./ci/Package.ps1 -Directory $publish -Unsigned -SkipInstaller:$SkipInstaller
} finally { Pop-Location }
