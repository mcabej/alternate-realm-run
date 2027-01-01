<#
.SYNOPSIS
  Fast incremental local Unity build & optional deploy for Alternate Realm Run.
  -Staging puts the build on the playtest site (apps box, https://alternate-realm-run.joshmccabe.dev) from any
  branch, even with uncommitted changes. With -NoUpload it only builds, dev menu and all, so you can look at it
  yourself without replacing what somebody is playing there. -Deploy promotes a build of origin/master to live (GitHub Pages).

.DESCRIPTION
  Mirrors Assets/, Packages/, and ProjectSettings/ into a persistent per-platform
  warm workspace under %LOCALAPPDATA%\RealmRunBuild\<Platform> so:
    - Library/Bee (incremental IL2CPP + shader/asset cache) stays permanently hot
      across branches and git worktrees.
    - Switching between WebGL and Android never triggers a Unity platform re-import.
    - Your git worktree stays clean (no multi-GB Library/ or build/ artifacts).

.EXAMPLE
  .\scripts\build.ps1 web
  .\scripts\build.ps1 web -Staging
  .\scripts\build.ps1 web -Staging -NoUpload -OutDir C:\somewhere
  .\scripts\build.ps1 web -Deploy
  .\scripts\build.ps1 web -Deploy -Preview
  .\scripts\build.ps1 web -Release -Deploy
  .\scripts\build.ps1 android
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [ValidateSet("web", "android")]
    [string]$Target = "web",

    [switch]$Deploy,
    [switch]$Staging,
    [switch]$NoUpload,
    [switch]$Preview,
    [switch]$Release,
    [switch]$Development,
    [string]$UnityPath,
    [string]$WarmRoot = (Join-Path $env:LOCALAPPDATA "RealmRunBuild"),
    [string]$OutDir
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$totalSw = [System.Diagnostics.Stopwatch]::StartNew()
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path

# 1. Locate Unity matching ProjectSettings/ProjectVersion.txt
$versionFile = Join-Path $repoRoot "ProjectSettings\ProjectVersion.txt"
$editorVersion = (Select-String -Path $versionFile -Pattern "^m_EditorVersion:\s*(\S+)" | Select-Object -First 1).Matches[0].Groups[1].Value
if (-not $UnityPath) {
    $candidates = @(
        "C:\Program Files\Unity\Hub\Editor\$editorVersion\Editor\Unity.exe",
        "$env:ProgramFiles\Unity\Hub\Editor\$editorVersion\Editor\Unity.exe"
    )
    $UnityPath = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $UnityPath -or -not (Test-Path $UnityPath)) {
    throw "Unity $editorVersion not found. Install it via Unity Hub or pass -UnityPath."
}

$isWeb = $Target -eq "web"
$platformName = if ($isWeb) { "WebGL" } else { "Android" }

# 1a. Staging is its own build (REALMRUN_STAGING defined) and goes to the apps box, never to live
if ($Staging) {
    if (-not $isWeb) { throw "-Staging is only supported for the 'web' target." }
    if ($Deploy) { throw "Use -Staging or -Deploy, not both: staging builds carry developer tooling that must not go live." }
    $stagingKey = Join-Path $env:USERPROFILE ".ssh\realmrun-staging"
    if (-not $NoUpload -and -not (Test-Path $stagingKey)) {
        throw "Staging key not found at $stagingKey. It is authorised on agent-007 to run only app-receive; see docs/BUILDS.md."
    }
}

if ($NoUpload -and $Deploy) { throw "Use -Deploy or -NoUpload, not both." }

# 1b. Fail fast before building if -Deploy would put gh-pages out of sync with origin/master
if ($Deploy) {
    if (-not $isWeb) {
        throw "-Deploy is only supported for the 'web' target."
    }

    & git -C $repoRoot fetch origin master --quiet
    if ($LASTEXITCODE -ne 0) {
        throw "Refusing to deploy: could not fetch origin/master to verify sync."
    }

    $headSha = (git -C $repoRoot rev-parse HEAD).Trim()
    $headShort = $headSha.Substring(0, 7)
    $remoteMasterSha = (git -C $repoRoot rev-parse origin/master).Trim()
    $remoteMasterShort = $remoteMasterSha.Substring(0, 7)

    & git -C $repoRoot merge-base --is-ancestor origin/master HEAD
    if ($LASTEXITCODE -ne 0) {
        throw "Refusing to deploy: HEAD ($headShort) is behind origin/master ($remoteMasterShort). Pull or rebase onto origin/master first."
    }

    if (-not $Preview) {
        $dirty = @(git -C $repoRoot status --porcelain)
        if ($dirty.Count -gt 0) {
            throw "Refusing to deploy: working tree has uncommitted changes. Commit and merge/push to origin/master first (or pass -Preview to deploy an unmerged branch)."
        }
        if ($headSha -ne $remoteMasterSha) {
            throw "Refusing to deploy: HEAD ($headShort) does not match origin/master ($remoteMasterShort). Push/merge to origin/master first (or pass -Preview to deploy an unmerged branch)."
        }
    }
}

$warmDir = Join-Path $WarmRoot $platformName
$buildOutput = if ($isWeb) {
    Join-Path $warmDir "build\WebGL\WebGL"
} else {
    Join-Path $warmDir "build\Android\Android.apk"
}
$logFile = Join-Path $warmDir "last-build.log"

Write-Host "==> Target: $platformName | Unity: $editorVersion | Warm workspace: $warmDir" -ForegroundColor Cyan

# Serialize concurrent builds for the same platform (e.g. parallel agents in different worktrees)
$mutexName = "Local\RealmRunBuild_$platformName"
$mutex = New-Object System.Threading.Mutex($false, $mutexName)
$hasLock = $false
try {
    $hasLock = $mutex.WaitOne(0)
    if (-not $hasLock) {
        Write-Host "    Waiting for another $platformName build to finish..." -ForegroundColor Yellow
        $hasLock = $mutex.WaitOne()
    }
} catch [System.Threading.AbandonedMutexException] {
    $hasLock = $true
}

try {
# 2. Fast delta sync of Assets, Packages, ProjectSettings (keeps Library/ and build/ untouched!)
$syncSw = [System.Diagnostics.Stopwatch]::StartNew()
New-Item -ItemType Directory -Force -Path $warmDir | Out-Null
foreach ($folder in @("Assets", "Packages", "ProjectSettings")) {
    $src = Join-Path $repoRoot $folder
    $dst = Join-Path $warmDir $folder
    # /MIR mirrors changes & deletions, /FFT handles 2-sec filesystem granularity, /NFL /NDL /NJH /NJS /NC /NS silences noise
    & robocopy $src $dst /MIR /FFT /R:2 /W:1 /NFL /NDL /NJH /NJS /NC /NS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) {
        throw "robocopy failed for $folder with exit code $LASTEXITCODE"
    }
}
# The line-up (docs/decisions/2027-01-01-main-character.md) is only tried out on staging, so the live download does not carry it
if (-not $Staging) {
    foreach ($folder in @("Models", "Textures", "Icons")) {
        $cast = Join-Path $warmDir "Assets\RealmRun\Resources\$folder\Cast"
        if (Test-Path $cast) { Remove-Item -Recurse -Force $cast }
        if (Test-Path "$cast.meta") { Remove-Item -Force "$cast.meta" }
    }
}
$syncSw.Stop()
Write-Host ("    Synced project files in {0:F1}s" -f $syncSw.Elapsed.TotalSeconds)

# 3. Run Unity batchmode build
$unitySw = [System.Diagnostics.Stopwatch]::StartNew()
$method = if ($isWeb) { "RealmRun.FastBuild.BuildWebGL" } else { "RealmRun.FastBuild.BuildAndroid" }
$unityArgs = @(
    "-batchmode",
    "-nographics",
    "-quit",
    "-projectPath", $warmDir,
    "-buildTarget", $platformName,
    "-executeMethod", $method,
    "-customBuildPath", $buildOutput,
    "-logfile", $logFile
)
if ($Release) { $unityArgs += "-releaseLto" }
if ($Development) { $unityArgs += "-development" }
if ($Staging) { $unityArgs += "-staging" }

Write-Host "    Running Unity ($method)..."
$proc = Start-Process -FilePath $UnityPath -ArgumentList $unityArgs -NoNewWindow -PassThru -Wait
$unitySw.Stop()

if ($proc.ExitCode -ne 0) {
    Write-Host "Unity build failed (exit code $($proc.ExitCode)). Last 60 lines of ${logFile}:" -ForegroundColor Red
    if (Test-Path $logFile) {
        Get-Content $logFile -Tail 60 | Write-Host
    }
    exit $proc.ExitCode
}

$summaryLine = Select-String -Path $logFile -Pattern "\[FastBuild\] Result:" | Select-Object -Last 1
if ($summaryLine) {
    Write-Host "    $($summaryLine.Line)" -ForegroundColor Green
}
Write-Host ("    Unity finished in {0:F1}s (log: $logFile)" -f $unitySw.Elapsed.TotalSeconds)

# Optionally copy build artifact out to a requested folder
if ($OutDir) {
    New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
    if ($isWeb) {
        & robocopy $buildOutput $OutDir /MIR /NFL /NDL /NJH /NJS /NC /NS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "Failed to copy WebGL output to $OutDir" }
    } else {
        Copy-Item -Force $buildOutput (Join-Path $OutDir "Android.apk")
    }
    Write-Host "    Copied output to $OutDir"
}

# 4a. Optional push to staging: the apps box via agent-007, through a key that can only run app-receive
if ($Staging -and -not $NoUpload) {
    $stageSw = [System.Diagnostics.Stopwatch]::StartNew()
    if (-not (Test-Path (Join-Path $buildOutput "index.html"))) {
        throw "Expected WebGL build output at $buildOutput\index.html"
    }
    $branchName = (git -C $repoRoot rev-parse --abbrev-ref HEAD).Trim()
    $label = "$branchName $((git -C $repoRoot rev-parse --short HEAD).Trim())"
    if (@(git -C $repoRoot status --porcelain).Count -gt 0) { $label += "+dirty" }
    # agent-007 keeps only [A-Za-z0-9._/+ -]; anything else is dropped here so the label survives
    $label = ($label -replace '[^A-Za-z0-9._/+ -]', '-')
    $tarExe = Join-Path $env:SystemRoot "System32\tar.exe"
    $sshExe = Join-Path $env:SystemRoot "System32\OpenSSH\ssh.exe"
    # Packed to a file first and given to ssh as its input: a pipe from PowerShell 5.1 puts a text marker (BOM)
    # in front of the data, which breaks the tar on the other side
    $tarFile = Join-Path $warmDir "staging.tar"
    try {
        & $tarExe -cf $tarFile -C $buildOutput .
        if ($LASTEXITCODE -ne 0) { throw "tar failed (exit code $LASTEXITCODE) packing $buildOutput" }
        Write-Host ("    Sending build to staging ({0}, {1:F1} MB)..." -f $label, ((Get-Item $tarFile).Length / 1MB))
        $sshArgs = "-i `"$stagingKey`" -o IdentitiesOnly=yes -o BatchMode=yes -o ConnectTimeout=15 " +
            "-o StrictHostKeyChecking=accept-new agent@agent-007 `"$label`""
        $sshProc = Start-Process -FilePath $sshExe -ArgumentList $sshArgs -RedirectStandardInput $tarFile `
            -NoNewWindow -Wait -PassThru
        if ($sshProc.ExitCode -ne 0) { throw "Staging deploy failed (exit code $($sshProc.ExitCode)). See the output above from agent-007." }
    } finally {
        Remove-Item -Force $tarFile -ErrorAction SilentlyContinue
    }
    $stageSw.Stop()
    Write-Host ("    Staging updated in {0:F1}s: https://alternate-realm-run.joshmccabe.dev" -f $stageSw.Elapsed.TotalSeconds) -ForegroundColor Green
}

# 4. Optional direct deploy of WebGL build to gh-pages (triggers ~12s GitHub Pages deploy workflow)
if ($Deploy) {
    if (-not $isWeb) {
        throw "-Deploy is only supported for the 'web' target."
    }
    $deploySw = [System.Diagnostics.Stopwatch]::StartNew()
    $indexHtml = Join-Path $buildOutput "index.html"
    if (-not (Test-Path $indexHtml)) {
        throw "Expected WebGL build output at $indexHtml"
    }

    $remoteUrl = (git -C $repoRoot remote get-url origin).Trim()
    $commitSha = (git -C $repoRoot rev-parse --short HEAD).Trim()
    $branchName = (git -C $repoRoot rev-parse --abbrev-ref HEAD).Trim()
    $stageDir = Join-Path $warmDir "gh-pages-stage"

    if (Test-Path $stageDir) { Remove-Item -Recurse -Force $stageDir }
    New-Item -ItemType Directory -Force -Path $stageDir | Out-Null
    & robocopy $buildOutput $stageDir /E /NFL /NDL /NJH /NJS /NC /NS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Failed to stage WebGL files for deploy" }

    # Prevent GitHub Pages Jekyll from ignoring files if ever served directly
    New-Item -ItemType File -Force -Path (Join-Path $stageDir ".nojekyll") | Out-Null

    # Include the lightweight pages publish workflow on gh-pages so pushing triggers GitHub Pages deploy automatically.
    # (actions/upload-pages-artifact excludes dot-directories like .github via --exclude=.[^/]* so it is never served.)
    $publishWfSrc = Join-Path $repoRoot ".github\workflows\publish-pages.yml"
    if (Test-Path $publishWfSrc) {
        $wfDstDir = Join-Path $stageDir ".github\workflows"
        New-Item -ItemType Directory -Force -Path $wfDstDir | Out-Null
        Copy-Item -Force $publishWfSrc (Join-Path $wfDstDir "publish-pages.yml")
    }

    Push-Location $stageDir
    try {
        git init -b gh-pages | Out-Null
        git add -A | Out-Null
        git commit -m "Deploy WebGL from $branchName ($commitSha)" | Out-Null
        git push --force $remoteUrl gh-pages:gh-pages
        if ($LASTEXITCODE -ne 0) { throw "git push to gh-pages failed" }
    } finally {
        Pop-Location
        Remove-Item -Recurse -Force $stageDir -ErrorAction SilentlyContinue
    }
    $deploySw.Stop()
    Write-Host ("    Pushed WebGL build to origin/gh-pages in {0:F1}s (GitHub Pages publishes in ~12s)" -f $deploySw.Elapsed.TotalSeconds) -ForegroundColor Green
}

$totalSw.Stop()
Write-Host ("==> Done in {0:F1}s | Output: $buildOutput" -f $totalSw.Elapsed.TotalSeconds) -ForegroundColor Cyan
} finally {
    if ($hasLock) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
