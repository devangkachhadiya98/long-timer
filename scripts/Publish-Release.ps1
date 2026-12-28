param(
    [switch]$Offline
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $repoRoot 'LongTimer.sln'
$appProject = Join-Path $repoRoot 'src\LongTimer.App\LongTimer.App.csproj'
$propsPath = Join-Path $repoRoot 'Directory.Build.props'
$issPath = Join-Path $repoRoot 'installer\LongTimer.iss'
$artifactsRoot = Join-Path $repoRoot 'artifacts'

[xml]$propsXml = Get-Content $propsPath
$appVersion = $propsXml.Project.PropertyGroup.Version.Trim()
if (-not $appVersion) { $appVersion = '1.0.0' }

$zipPath = Join-Path $artifactsRoot 'LongTimer-win-x64.zip'
$setupExeName = "LongTimer-Setup-$appVersion.exe"
$setupExePath = Join-Path $artifactsRoot $setupExeName
$checksumsPath = Join-Path $artifactsRoot 'SHA256SUMS.txt'

function Find-Iscc {
    $cmd = Get-Command iscc -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $candidates = @(
        'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
        'C:\Program Files\Inno Setup 6\ISCC.exe',
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
    )
    foreach ($candidate in $candidates) {
        if (Test-Path $candidate) { return $candidate }
    }
    return $null
}

$tempWork = Join-Path ([IO.Path]::GetTempPath()) ('LongTimer-Release-' + [Guid]::NewGuid().ToString('N'))
$buildDir = Join-Path $tempWork 'build'
$publishBuildDir = Join-Path $tempWork 'publish-build'
$renderDir = Join-Path $tempWork 'render'
$publishStandaloneDir = Join-Path $tempWork 'publish-standalone'
$zipStagingDir = Join-Path $tempWork 'zip-staging'

try {
    Write-Host '1/5 Building Release solution...' -ForegroundColor Cyan
    $buildArgs = @('build', $solution, '-c', 'Release', '--artifacts-path', $buildDir)
    if ($Offline) { $buildArgs += @('--source', (Join-Path $env:USERPROFILE '.nuget\packages')) }
    & dotnet @buildArgs
    if ($LASTEXITCODE -ne 0) { throw 'Release build failed.' }

    Write-Host '2/5 Running xUnit test suite...' -ForegroundColor Cyan
    dotnet test $solution -c Release --artifacts-path $buildDir --no-build --verbosity normal
    if ($LASTEXITCODE -ne 0) { throw 'Unit tests failed.' }

    Write-Host '3/5 Running headless UI verification...' -ForegroundColor Cyan
    $exe = Get-ChildItem -Path (Join-Path $buildDir 'bin\LongTimer.App') -Filter 'LongTimer.exe' -Recurse |
        Select-Object -First 1 -ExpandProperty FullName
    if (-not $exe) { throw 'Built LongTimer.exe could not be located.' }

    $proc = Start-Process -FilePath $exe -ArgumentList @('--render', $renderDir, '1220') -Wait -PassThru
    if ($proc.ExitCode -ne 0) { throw "UI verification failed with exit code $($proc.ExitCode)." }
    $validationFile = Join-Path $renderDir 'UI-validation.txt'
    if (-not (Test-Path $validationFile)) { throw 'UI-validation.txt was not generated.' }
    $lines = Get-Content $validationFile
    Write-Host "UI checks passed: $($lines.Count)" -ForegroundColor Green

    Write-Host '4/5 Publishing self-contained win-x64 bundle & portable ZIP...' -ForegroundColor Cyan
    New-Item -ItemType Directory -Path $artifactsRoot -Force | Out-Null
    New-Item -ItemType Directory -Path $publishStandaloneDir -Force | Out-Null
    New-Item -ItemType Directory -Path $zipStagingDir -Force | Out-Null
    if (Test-Path $zipPath) { Remove-Item -Force $zipPath }

    $publishArgs = @('publish', $appProject, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true', '-p:PublishReadyToRun=true', '-p:ContinuousIntegrationBuild=true', '-p:DebugType=none', '-p:DebugSymbols=false', '--artifacts-path', $publishBuildDir, '-o', $publishStandaloneDir)
    if ($Offline) { $publishArgs += @('--source', (Join-Path $env:USERPROFILE '.nuget\packages')) }
    & dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) { throw 'Self-contained dotnet publish failed.' }

    # Remove debug symbols from end-user distribution packages
    Get-ChildItem -Path $publishStandaloneDir -Filter '*.pdb' -Recurse | Remove-Item -Force

    Copy-Item (Join-Path $repoRoot 'README.md') (Join-Path $publishStandaloneDir 'README.md') -Force
    Copy-Item (Join-Path $repoRoot 'LICENSE') (Join-Path $publishStandaloneDir 'LICENSE') -Force

    Copy-Item -Path (Join-Path $publishStandaloneDir '*') -Destination $zipStagingDir -Recurse -Force
    Compress-Archive -Path (Join-Path $zipStagingDir '*') -DestinationPath $zipPath -CompressionLevel Optimal -Force

    Write-Host '5/5 Compiling Windows Setup installer...' -ForegroundColor Cyan
    $iscc = Find-Iscc
    if (-not $iscc) { throw 'Inno Setup compiler (ISCC.exe) not found. Install JRSoftware.InnoSetup to build Setup.exe.' }

    if (Test-Path $setupExePath) { Remove-Item -Force $setupExePath }

    & $iscc "/Q" "/DMyAppVersion=$appVersion" "/DSourceDir=$publishStandaloneDir" "/DOutputDir=$artifactsRoot" $issPath
    if ($LASTEXITCODE -ne 0) { throw "ISCC installer build failed with exit code $LASTEXITCODE." }

    $setupHash = (Get-FileHash $setupExePath -Algorithm SHA256).Hash.ToLowerInvariant()
    $zipHash = (Get-FileHash $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
    [System.IO.File]::WriteAllLines($checksumsPath, @(
        "$setupHash  $setupExeName",
        "$zipHash  LongTimer-win-x64.zip"
    ), [System.Text.UTF8Encoding]::new($false))

    Write-Host ''
    Write-Host "Windows Installer ready: $setupExePath" -ForegroundColor Green
    Write-Host "SHA-256 ($setupExeName): $setupHash"
    Write-Host "Portable ZIP ready:      $zipPath" -ForegroundColor Green
    Write-Host "SHA-256 (ZIP):           $zipHash"
} finally {
    if (Test-Path $tempWork) { Remove-Item -Recurse -Force $tempWork -ErrorAction SilentlyContinue }
}
