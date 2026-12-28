# Fetches the VM's nightly database copies (made by deploy/backup.sh) to this Windows computer, over SSH with the deploy
# key. Fetches only the copies missing here, checks each one's SHA-256 against the VM's, keeps the newest $Keep copies
# and writes one line per run to pull.log in the backup folder. It only reads from the VM.
#
# Once, to run it every day at 12:00 (when the computer was off then, it runs as soon as it is on again):
#   powershell -NoProfile -ExecutionPolicy Bypass -File deploy\pull-backups.ps1 -Register
# By hand:
#   powershell -NoProfile -ExecutionPolicy Bypass -File deploy\pull-backups.ps1
param(
    [string]$VmHost = "136.116.61.108",
    [string]$VmUser = "khachapuridzelukacpp",
    [string]$Key = (Join-Path $HOME "dgroup_deploy_key"),
    [string]$RemoteFolder = "BuildMore/backups",
    [string]$Destination = $(if ($env:OneDrive) { Join-Path $env:OneDrive "Backups\BuildMore" } else { Join-Path $HOME "Backups\BuildMore" }),
    [int]$Keep = 60,
    [switch]$Register
)

$ErrorActionPreference = "Continue"
$taskName = "BuildMore backups"

if ($Register) {
    $arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$PSCommandPath`""
    $action = New-ScheduledTaskAction -Execute "powershell.exe" -Argument $arguments
    $trigger = New-ScheduledTaskTrigger -Daily -At "12:00"
    $settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Minutes 30)
    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Settings $settings -Description "Fetches BuildMore's nightly database copies from the VM to $Destination" -Force | Out-Null
    Write-Host "Registered the task '$taskName'. Fetching now..."
}

New-Item -ItemType Directory -Force -Path $Destination -ErrorAction Stop | Out-Null
$log = Join-Path $Destination "pull.log"

function Write-Log([string]$text) {
    $line = "{0} {1}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $text
    Add-Content -Path $log -Value $line -Encoding UTF8
    Write-Host $line
}

$sshOptions = @("-i", $Key, "-o", "BatchMode=yes", "-o", "ConnectTimeout=20")
$target = "$VmUser@$VmHost"

try {
    $remote = & ssh @sshOptions $target "ls -1 $RemoteFolder" 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "could not reach the VM: $(($remote | ForEach-Object { "$_" }) -join ' ')"
    }
    $dumps = @($remote | ForEach-Object { "$_" } | Where-Object { $_ -match '^buildmore-\d{4}-\d{2}-\d{2}\.dump$' } | Sort-Object)
    $fetched = 0
    $today = "buildmore-{0}.dump" -f (Get-Date -Format "yyyy-MM-dd")

    foreach ($name in $dumps) {
        $file = Join-Path $Destination $name
        if ((Test-Path $file) -and ($name -ne $today)) {
            continue
        }
        $expected = ((& ssh @sshOptions $target "cat $RemoteFolder/$name.sha256") -split '\s+')[0]
        if ($LASTEXITCODE -ne 0 -or -not $expected) {
            throw "no checksum on the VM for $name"
        }
        if ((Test-Path $file) -and ((Get-FileHash $file -Algorithm SHA256 -ErrorAction Stop).Hash -eq $expected.ToUpper())) {
            continue
        }
        $partial = "$file.partial"
        & scp -q @sshOptions "${target}:$RemoteFolder/$name" $partial
        if ($LASTEXITCODE -ne 0) {
            throw "download of $name failed"
        }
        $actual = (Get-FileHash $partial -Algorithm SHA256 -ErrorAction Stop).Hash
        if ($actual -ne $expected.ToUpper()) {
            Remove-Item $partial -Force
            throw "$name arrived damaged (checksum differs); it is fetched again on the next run"
        }
        Move-Item $partial $file -Force -ErrorAction Stop
        $fetched++
    }

    $old = @(Get-ChildItem $Destination -Filter "buildmore-*.dump" | Sort-Object Name | Select-Object -SkipLast $Keep)
    $old | Remove-Item -Force

    $newest = Get-ChildItem $Destination -Filter "buildmore-*.dump" | Sort-Object Name | Select-Object -Last 1
    Write-Log ("fetched {0}, removed {1}, newest here: {2}" -f $fetched, $old.Count, $(if ($newest) { $newest.Name } else { "none" }))
}
catch {
    Write-Log "FAILED: $($_.Exception.Message)"
    exit 1
}
