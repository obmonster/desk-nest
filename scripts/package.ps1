[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$projectRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $projectRoot "DeskNest.csproj"
$installerScript = Join-Path $projectRoot "installer\DeskNest.iss"
$installerOutput = Join-Path $projectRoot "bin\Installer\DeskNest-Setup-1.0.0-win-x64.exe"

$dotnetCommand = Get-Command dotnet.exe -ErrorAction SilentlyContinue
$dotnetPath = if ($null -ne $dotnetCommand) {
    $dotnetCommand.Source
}
else {
    Join-Path $env:ProgramFiles "dotnet\dotnet.exe"
}

$isccCommand = Get-Command ISCC.exe -ErrorAction SilentlyContinue
$isccCandidates = @(
    $(if ($null -ne $isccCommand) { $isccCommand.Source }),
    (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"),
    (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe"),
    (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe")
) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
$isccPath = $isccCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1

if (-not (Test-Path -LiteralPath $dotnetPath)) {
    throw "dotnet.exe was not found. Install the .NET SDK or add dotnet to PATH."
}

if ($null -eq $isccPath) {
    throw "Inno Setup 6 was not found. Run: winget install --id JRSoftware.InnoSetup -e"
}

Push-Location $projectRoot
try {
    & $dotnetPath publish $projectPath `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        --nologo
    if ($LASTEXITCODE -ne 0) {
        throw "DeskNest publish failed with exit code $LASTEXITCODE."
    }

    & $isccPath /Qp $installerScript
    if ($LASTEXITCODE -ne 0) {
        throw "Installer compilation failed with exit code $LASTEXITCODE."
    }
}
finally {
    Pop-Location
}

if (-not (Test-Path -LiteralPath $installerOutput)) {
    throw "Installer compilation finished, but the expected output was not found: $installerOutput"
}

$installer = Get-Item -LiteralPath $installerOutput
Write-Host "Installer created: $($installer.FullName)"
Write-Host "File size: $([Math]::Round($installer.Length / 1MB, 2)) MB"
