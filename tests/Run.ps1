$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -ne 'Desktop' -or [Threading.Thread]::CurrentThread.GetApartmentState() -ne 'STA') {
    & powershell.exe -NoProfile -STA -File $PSCommandPath
    if ($LASTEXITCODE) {throw "STA runner exited $LASTEXITCODE"}
    return
}
$src = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../publish')).ProviderPath
$stage = Join-Path $PSScriptRoot ('../build-output/test-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($stage)
foreach($file in 'SagaLauncher.exe','Saga.Updater.dll','Newtonsoft.Json.dll','launcher.ini') {
    Copy-Item -LiteralPath (Join-Path $src $file) -Destination $stage
}
Copy-Item -LiteralPath (Join-Path $src 'SagaLauncher.exe.config') -Destination (Join-Path $stage 'Smoke.exe.config')
$fx = [System.Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()
$wpf = Join-Path $fx WPF
& "$fx\csc.exe" /nologo /target:exe /platform:anycpu /optimize+ "/out:$stage\Smoke.exe" "/reference:$stage\SagaLauncher.exe" "/reference:$stage\Saga.Updater.dll" "/reference:$wpf\PresentationCore.dll" "/reference:$wpf\PresentationFramework.dll" "/reference:$wpf\WindowsBase.dll" "/reference:$fx\System.Xaml.dll" "/reference:$fx\System.Net.Http.dll" "$PSScriptRoot\Smoke.cs"
if($LASTEXITCODE) {throw "csc failed: $LASTEXITCODE"}
& "$stage\Smoke.exe"
if($LASTEXITCODE) {throw "Smoke tests failed: $LASTEXITCODE"}
