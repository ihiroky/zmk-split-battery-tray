[CmdletBinding(SupportsShouldProcess)]
param(
    [switch]$StartOnLogin
)

$ErrorActionPreference = 'Stop'

function New-BatteryTrayShortcut {
    param(
        [string]$Folder,
        [string]$Target
    )

    $shell = New-Object -ComObject WScript.Shell
    $shortcutPath = Join-Path $Folder 'ZMK Split Battery Tray.lnk'
    $shortcut = $shell.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $Target
    $shortcut.WorkingDirectory = Split-Path -Parent $Target
    $shortcut.IconLocation = "$Target,0"
    $shortcut.Description = 'Show ZMK split keyboard battery levels'
    $shortcut.Save()

    $legacyShortcut = Join-Path $Folder 'ZMK Split Battery.lnk'
    if (Test-Path -LiteralPath $legacyShortcut -PathType Leaf) {
        Remove-Item -LiteralPath $legacyShortcut
    }
}

$installDirectory = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\ZmkSplitBatteryTray'
$desktop = [Environment]::GetFolderPath('DesktopDirectory')
$startup = [Environment]::GetFolderPath('Startup')
$legacyStartup = Join-Path $startup 'ZMK Split Battery.lnk'
$createStartupShortcut = $StartOnLogin -or (Test-Path -LiteralPath $legacyStartup -PathType Leaf)
$action = 'Install ZMK Split Battery Tray and create a desktop shortcut'
if ($createStartupShortcut) {
    $action += ' and a startup shortcut'
}
if (-not $PSCmdlet.ShouldProcess($installDirectory, $action)) {
    return
}

$project = Join-Path $PSScriptRoot 'BatteryTray\BatteryTray.csproj'
$architecture = [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString().ToLowerInvariant()
$publishDirectory = Join-Path $installDirectory ([Guid]::NewGuid().ToString())
$installedExe = Join-Path $installDirectory 'BatteryTray.exe'

try {
    dotnet publish $project --configuration Release --runtime "win-$architecture" --no-self-contained -p:PublishSingleFile=true -p:DebugType=embedded --output $publishDirectory
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE."
    }

    $publishedExe = Join-Path $publishDirectory 'BatteryTray.exe'
    if (Test-Path -LiteralPath $installedExe) {
        try {
            [System.IO.File]::Replace($publishedExe, $installedExe, [NullString]::Value)
        } catch [System.IO.IOException] {
            throw "Could not replace $installedExe. Exit ZMK Split Battery Tray if it is running and try again. $($_.Exception.Message)"
        }
    } else {
        [System.IO.File]::Move($publishedExe, $installedExe)
    }
} finally {
    if (Test-Path -LiteralPath $publishDirectory) {
        Remove-Item -LiteralPath $publishDirectory -Recurse -Force
    }
}

New-BatteryTrayShortcut -Folder $desktop -Target $installedExe
if ($createStartupShortcut) {
    New-BatteryTrayShortcut -Folder $startup -Target $installedExe
}

Write-Output "Installed $installedExe"
