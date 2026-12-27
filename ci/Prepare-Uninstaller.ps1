[CmdletBinding()]
param([switch]$UseSigned)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath "$PSScriptRoot/..").Path
$stage=Join-Path $root 'build-output/stub'
$app=Join-Path $root 'build-output/signed-launcher'
if(!$UseSigned) {
    if(Test-Path -LiteralPath $stage){throw 'Use a clean runner for each signing job.'}
    New-Item -ItemType Directory -Path $stage | Out-Null
    & "$PSScriptRoot/Package.ps1" -Directory $app -SignedUninstallerDir $stage -GenerateUninstaller
    return
}
$stub=@(Get-ChildItem -LiteralPath $stage -File -Filter 'uninst-6.7.*-*.e32')
if($stub.Count -ne 1){throw 'Expected one Inno Setup uninstaller.'}
$signed=Join-Path $root 'build-output/signed-uninstaller'
& "$PSScriptRoot/Verify.ps1" -Kind Uninstaller -Directory $signed
Copy-Item -LiteralPath "$signed/SagaUninstall.exe" -Destination $stub[0].FullName -Force
& "$PSScriptRoot/Package.ps1" -Directory $app -SignedUninstallerDir $stage
