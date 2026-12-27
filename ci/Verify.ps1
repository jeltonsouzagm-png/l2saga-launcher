[CmdletBinding()]
param([Parameter(Mandatory)][string]$Directory,
      [ValidateSet('Launcher','Setup','Uninstaller')][string]$Kind='Launcher',
      [switch]$Unsigned)
$ErrorActionPreference='Stop'
$version=([xml](Get-Content -LiteralPath "$PSScriptRoot/../Directory.Build.props" -Raw)).Project.PropertyGroup.Version
if($version -notmatch '^\d+\.\d+\.\d+$'){throw 'Invalid release version.'}
$items=switch($Kind){
    Launcher {'SagaLauncher.exe';'Saga.Updater.dll'}
    Setup {'L2SagaClub-Setup.exe'}
    Uninstaller {'SagaUninstall.exe'}
}
foreach($name in $items){
    $file=Get-Item -LiteralPath (Join-Path $Directory $name)
    $vi=$file.VersionInfo
    # Inno Setup assigns its own FileVersion to the uninstaller stub.
    $invalidVersion=($Kind -ne 'Uninstaller' -and $vi.FileVersion.Trim() -cne "$version.0")
    if($vi.ProductName.Trim() -cne 'L2 Saga Club Launcher' -or $vi.CompanyName.Trim() -cne 'L2 Saga Club' -or $vi.ProductVersion.Trim() -cne $version -or $invalidVersion){
        throw "Wrong metadata on $name. Check product name and version."
    }
    $sig=Get-AuthenticodeSignature -LiteralPath $file.FullName
    if($Unsigned){
        if($sig.Status -ne 'NotSigned'){throw "Unexpected signature on build input $name."}
    } else {
        if($sig.Status -ne 'Valid' -or $null -eq $sig.TimeStamperCertificate -or
           $sig.SignerCertificate.GetNameInfo([System.Security.Cryptography.X509Certificates.X509NameType]::SimpleName,$false) -cne 'SignPath Foundation'){
            throw "Missing valid timestamped SignPath Foundation signature on $name."
        }
    }
    Write-Host "$name | $($vi.ProductName.Trim()) $version | $($sig.Status)"
}
