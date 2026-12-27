[CmdletBinding()]
param([Parameter(Mandatory)][string]$Directory, [switch]$Unsigned, [switch]$SkipInstaller,
      [string]$SignedUninstallerDir='', [switch]$GenerateUninstaller)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath "$PSScriptRoot/..").Path
$version=([xml](Get-Content -LiteralPath "$root/Directory.Build.props" -Raw)).Project.PropertyGroup.Version
$dir=(Resolve-Path -LiteralPath $Directory).Path
& "$PSScriptRoot/Verify.ps1" -Directory $dir -Kind Launcher -Unsigned:$Unsigned
$dest=if($Unsigned){"$root/dist/unsigned"}else{"$root/dist/verified"}
New-Item -ItemType Directory -Force -Path $dest | Out-Null
$stage=Join-Path $root ('build-output/package-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
foreach($name in (Get-Content "$PSScriptRoot/runtime.txt")){
    $source=if($name -in @('SagaLauncher.exe','Saga.Updater.dll')){$dir}else{"$root/publish"}
    Copy-Item -LiteralPath (Join-Path $source $name) -Destination $stage
}
Copy-Item -LiteralPath "$root/distribution/READ-ME-PORTABLE.txt" -Destination $stage
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive="$stage.zip"
[IO.Compression.ZipFile]::CreateFromDirectory($stage,$archive)
Copy-Item -LiteralPath $archive -Destination "$dest/L2SagaClub-Portable-$version.zip" -Force
if($SkipInstaller){return}
if(!$Unsigned -and !$SignedUninstallerDir){throw 'Signed installer builds need a signed uninstaller directory.'}
$iscc=$env:INNO_ISCC
if(!$iscc){$iscc=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Inno Setup 6/ISCC.exe'}
if(!(Test-Path -LiteralPath $iscc -PathType Leaf)){throw 'Provide Inno Setup 6.7.x via INNO_ISCC.'}
$options=@('/Q',"/DAppVersion=$version","/DPublishDir=$stage","/DOutputPath=$root/build-output/pre-sign")
if($SignedUninstallerDir){
    $options+=@('/DSignPathExternal',"/DSignPathUninstallerDir=$SignedUninstallerDir")
}
& $iscc @options "$root/installer/SagaLauncher.iss"
$exitCode=$LASTEXITCODE
if($GenerateUninstaller){
    if(!$SignedUninstallerDir -or $exitCode -ne 2){throw 'Expected the initial uninstaller request.'}
    $request=@(Get-ChildItem -LiteralPath $SignedUninstallerDir -Filter 'uninst-6.7.*-*.e32' -File)
    if($request.Count -ne 1){throw 'Unexpected number of uninstallers.'}
    $pending=Join-Path $root 'build-output/uninstaller-request'
    New-Item -ItemType Directory -Force -Path $pending | Out-Null
    Copy-Item -LiteralPath $request[0].FullName -Destination "$pending/SagaUninstall.exe" -Force
    & "$PSScriptRoot/Verify.ps1" -Directory $pending -Kind Uninstaller -Unsigned
    $global:LASTEXITCODE=0
    return
}
if($exitCode){throw 'Inno Setup compilation failed.'}
& "$PSScriptRoot/Verify.ps1" -Directory "$root/build-output/pre-sign" -Kind Setup -Unsigned
if($Unsigned){
    Copy-Item -LiteralPath "$root/build-output/pre-sign/L2SagaClub-Setup.exe" -Destination $dest -Force
}
