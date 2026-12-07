# Install DUO for the current Windows user. Requires Windows PowerShell 5.1+ and .NET Framework 4.8.
[CmdletBinding()]
param([switch]$NoLaunch)

$ErrorActionPreference = 'Stop'
$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$stage = Join-Path $tempRoot ('duo-install-' + [Guid]::NewGuid().ToString('N'))
$installDir = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\DUO'
$programs = [Environment]::GetFolderPath('Programs')
$shortcutPath = Join-Path $programs 'DUO.lnk'
$exe = Join-Path $installDir 'DUO.exe'

function Publish-File([string]$Source, [string]$Target) {
    # Stage in the target directory so the replacement stays on the same volume.
    $pending = $Target + '.' + [Guid]::NewGuid().ToString('N') + '.tmp'
    try {
        [IO.File]::Copy($Source, $pending)
        if ([IO.File]::Exists($Target)) {
            [IO.File]::Replace($pending, $Target, [System.Management.Automation.Language.NullString]::Value)
        } else {
            [IO.File]::Move($pending, $Target)
        }
    } finally {
        if ([IO.File]::Exists($pending)) { [IO.File]::Delete($pending) }
    }
}

$mutex = New-Object Threading.Mutex($false, ('Local\DuoInstaller-' + [Security.Principal.WindowsIdentity]::GetCurrent().User.Value))
$locked = $false
try {
    try { $locked = $mutex.WaitOne(0) } catch [Threading.AbandonedMutexException] { $locked = $true }
    if (-not $locked) { throw 'Another DUO installation is in progress.' }
    if (Get-Process -Name DUO -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) {
        throw 'Quit the installed DUO from its tray menu and run this command again.'
    }
    [void][IO.Directory]::CreateDirectory($stage)
    if ($PSCommandPath -and $PSScriptRoot -and (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'src\Program.cs'))) {
        $source = $PSScriptRoot
    } else {
        $archive = Join-Path $stage 'DUO.zip'
        Invoke-WebRequest -UseBasicParsing -Uri 'https://codeload.github.com/icschlup/DUO/zip/refs/heads/main' -OutFile $archive
        Expand-Archive -LiteralPath $archive -DestinationPath $stage
        $source = Join-Path $stage 'DUO-main'
    }
    # Compile in a private staging directory, including when a portable copy is already running.
    $build = Join-Path $stage 'build'
    [void][IO.Directory]::CreateDirectory($build)
    foreach ($name in @('src','art','build.cmd')) {
        Copy-Item -LiteralPath (Join-Path $source $name) -Destination $build -Recurse
    }
    & (Join-Path $build 'build.cmd')
    if ($LASTEXITCODE -ne 0) { throw 'DUO build failed. Check the .NET Framework compiler.' }

    [void][IO.Directory]::CreateDirectory($installDir)
    [void][IO.Directory]::CreateDirectory($programs)
    foreach ($name in @('LICENSE.md','THIRD_PARTY_NOTICES.md')) {
        Publish-File (Join-Path $source $name) (Join-Path $installDir $name)
    }
    Publish-File (Join-Path $build 'bin\DUO.exe') $exe
    $shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $exe
    $shortcut.WorkingDirectory = $installDir
    $shortcut.IconLocation = $exe + ',0'
    $shortcut.Save()
    Write-Output "DUO installed: $exe"
    if (-not $NoLaunch) { Start-Process -FilePath $exe -WorkingDirectory $installDir }
} finally {
    if ([IO.Directory]::Exists($stage) -and [IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($stage)).TrimEnd('\') -eq $tempRoot.TrimEnd('\') -and
        [IO.Path]::GetFileName($stage) -match '^duo-install-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
    if ($locked) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
