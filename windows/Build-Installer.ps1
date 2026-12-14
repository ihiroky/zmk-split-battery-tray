[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+(\.\d+)?$')]
    [string]$Version = '0.1.0'
)

$ErrorActionPreference = 'Stop'
$command = Get-Command ISCC.exe -CommandType Application -ErrorAction SilentlyContinue
$compiler = $command.Source
if (-not $compiler) {
    $compiler = @((Join-Path $env:LOCALAPPDATA 'Programs'), ${env:ProgramFiles(x86)}, $env:ProgramFiles) |
        Where-Object { $_ } |
        ForEach-Object { Join-Path $_ 'Inno Setup 6\ISCC.exe' } |
        Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
        Select-Object -First 1
}
if (-not $compiler) {
    throw 'Inno Setup 6 is required. Install it with winget install --id JRSoftware.InnoSetup --exact.'
}

$project = Join-Path $PSScriptRoot 'BatteryTray\BatteryTray.csproj'
$script = Join-Path $PSScriptRoot 'installer\BatteryTray.iss'
$outputDirectory = Join-Path (Split-Path -Parent $PSScriptRoot) 'dist\windows'
$publishDirectory = Join-Path ([IO.Path]::GetTempPath()) ("zmk-battery-" + [Guid]::NewGuid())

try {
    dotnet publish $project --configuration Release --runtime win-x64 --self-contained -p:DebugType=embedded --output $publishDirectory
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE."
    }

    & $compiler "/DAppVersion=$Version" "/DPublishDirectory=$publishDirectory" "/O$outputDirectory" $script
    if ($LASTEXITCODE -ne 0) {
        throw "Inno Setup compilation failed with exit code $LASTEXITCODE."
    }
} finally {
    if (Test-Path -LiteralPath $publishDirectory) {
        Remove-Item -LiteralPath $publishDirectory -Recurse -Force
    }
}
