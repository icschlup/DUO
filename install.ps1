# Install DUO for the current Windows user. Requires Windows PowerShell 5.1+ and .NET Framework 4.8.
[CmdletBinding()]
param([switch]$NoLaunch,
      [ValidatePattern('^[0-9a-f]{40}$')][string]$Revision,
      [ValidateRange(0,2147483647)][int]$UpdateProcessId = 0)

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
$restartPath = $null
try {
    try { $locked = $mutex.WaitOne(0) } catch [Threading.AbandonedMutexException] { $locked = $true }
    if (-not $locked) { throw 'Another DUO installation is in progress.' }
    if (Get-Process -Name DUO -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe -and $_.Id -ne $UpdateProcessId }) {
        throw 'Quit the installed DUO from its tray menu and run this command again.'
    }
    [void][IO.Directory]::CreateDirectory($stage)
    if (!$Revision -and $PSCommandPath -and $PSScriptRoot -and (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'src\Program.cs'))) {
        $source = $PSScriptRoot
        if ((Get-Command git -ErrorAction SilentlyContinue) -and (Test-Path -LiteralPath (Join-Path $source '.git'))) {
            $head = git -C $source rev-parse HEAD
            if ($LASTEXITCODE -eq 0 -and $head -cmatch '^[0-9a-f]{40}$' -and !(git -C $source status --porcelain)) { $Revision = $head }
        }
    } else {
        if (!$Revision) { $Revision = (Invoke-RestMethod 'https://api.github.com/repos/icschlup/DUO/git/ref/heads/main').object.sha }
        if ($Revision -cnotmatch '^[0-9a-f]{40}$') { throw 'Invalid DUO revision.' }
        $archive = Join-Path $stage 'DUO.zip'
        Invoke-WebRequest -UseBasicParsing -Uri "https://codeload.github.com/icschlup/DUO/zip/$Revision" -OutFile $archive
        Expand-Archive -LiteralPath $archive -DestinationPath $stage
        $source = Join-Path $stage "DUO-$Revision"
    }
    # Compile in a private staging directory, including when a portable copy is already running.
    $build = Join-Path $stage 'build'
    [void][IO.Directory]::CreateDirectory($build)
    foreach ($name in @('src','art','build.cmd')) {
        Copy-Item -LiteralPath (Join-Path $source $name) -Destination $build -Recurse
    }
    if ($Revision) {
        [IO.File]::WriteAllText((Join-Path $build 'src\BuildRevision.g.cs'),
            ('[assembly: System.Reflection.AssemblyInformationalVersion("{0}")]' -f $Revision))
    }
    & (Join-Path $build 'build.cmd')
    if ($LASTEXITCODE -ne 0) { throw 'DUO build failed. Check the .NET Framework compiler.' }

    [void][IO.Directory]::CreateDirectory($installDir)
    [void][IO.Directory]::CreateDirectory($programs)
    foreach ($name in @('LICENSE.md','THIRD_PARTY_NOTICES.md')) {
        Publish-File (Join-Path $source $name) (Join-Path $installDir $name)
    }
    if ($UpdateProcessId) {
        $old = Get-Process -Id $UpdateProcessId -ErrorAction Stop
        if ($old.ProcessName -ne 'DUO' -or $old.SessionId -ne (Get-Process -Id $PID).SessionId) { throw 'DUO process changed.' }
        $previousExe = $old.Path
        $ready = [Threading.EventWaitHandle]::OpenExisting("Local\DUO-update-$UpdateProcessId")
        try { [void]$ready.Set() } finally { $ready.Dispose() }
        if (!$old.WaitForExit(10000)) { throw 'DUO could not close. Please retry.' }
        $restartPath = $previousExe
    }
    Publish-File (Join-Path $build 'bin\DUO.exe') $exe
    $shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $exe
    $shortcut.WorkingDirectory = $installDir
    $shortcut.IconLocation = $exe + ',0'
    $shortcut.Save()
    Write-Output "DUO installed: $exe"
    if (-not $NoLaunch) { Start-Process -FilePath $exe -WorkingDirectory $installDir }
    $restartPath = $null
} finally {
    if ($restartPath -and (Test-Path -LiteralPath $restartPath -PathType Leaf)) { Start-Process -FilePath $restartPath }
    if ([IO.Directory]::Exists($stage) -and [IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($stage)).TrimEnd('\') -eq $tempRoot.TrimEnd('\') -and
        [IO.Path]::GetFileName($stage) -match '^duo-install-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
    if ($locked) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
