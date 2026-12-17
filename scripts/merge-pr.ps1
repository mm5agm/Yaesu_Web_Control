# Merges one pull request into develop, but only when every check has passed.
#
#   ./scripts/merge-pr.ps1 123            check, then merge
#   ./scripts/merge-pr.ps1 123 -CheckOnly say whether it would merge, and stop
#   ./scripts/merge-pr.ps1 123 -ContributorApproved
#                                         for someone else's PR, after Colin's go
#
# "Passed" means success, skipped or neutral. Cancelled, failed, timed out,
# queued and still running all refuse: a Mac build that GitHub never found a
# machine for comes back as cancelled, and cancelled proves nothing.
#
# Shared by Yaesu Web Control and Icom Web Control (core/scripts/merge-pr.ps1);
# each app has a small scripts/merge-pr.ps1 that calls this one. It works on
# the repository of the folder it is run from. Windows PowerShell 5.1 is fine.
param(
    [Parameter(Mandatory = $true, Position = 0)][int]$Number,
    [switch]$CheckOnly,
    [switch]$ContributorApproved
)

$ErrorActionPreference = 'Stop'
$owner = 'mm5agm'
$base = 'develop'

function Get-Pr {
    $json = gh pr view $Number --json number,title,state,isDraft,author,baseRefName,headRefOid,mergeable,statusCheckRollup
    if ($LASTEXITCODE -ne 0) { throw "Could not read PR #$Number from GitHub." }
    return ($json | Out-String | ConvertFrom-Json)
}

$pr = Get-Pr
# GitHub works out "mergeable" on demand, so the first answer can be UNKNOWN.
if ($pr.state -eq 'OPEN' -and $pr.mergeable -eq 'UNKNOWN') {
    Start-Sleep -Seconds 4
    $pr = Get-Pr
}

Write-Host "PR #$($pr.number): $($pr.title)"
$refuse = @()

if ($pr.state -ne 'OPEN') { $refuse += "it is $($pr.state), not open" }
if ($pr.isDraft) { $refuse += 'it is a draft' }
if ($pr.baseRefName -ne $base) { $refuse += "it targets $($pr.baseRefName), not $base" }
if ($pr.state -eq 'OPEN' -and $pr.mergeable -ne 'MERGEABLE') {
    $refuse += "GitHub says it cannot be merged cleanly ($($pr.mergeable))"
}
if ($pr.author.login -ne $owner -and -not $ContributorApproved) {
    $refuse += "it is by $($pr.author.login), not $owner; it needs Colin's go, then -ContributorApproved"
}

$sawTest = $false
$checks = @($pr.statusCheckRollup | Where-Object { $_ })
foreach ($c in $checks) {
    if ($c.__typename -eq 'StatusContext') {
        $name = $c.context
        $result = $c.state
    }
    else {
        $name = $c.name
        $result = $c.conclusion
        if ($c.status -ne 'COMPLETED') { $result = $c.status }
    }
    if ($name -eq 'test') { $sawTest = $true }
    Write-Host ("  {0,-12} {1}" -f $result, $name)
    if (@('SUCCESS', 'SKIPPED', 'NEUTRAL') -notcontains $result) { $refuse += "check '$name' is $result" }
}
# Straight after a push the list can be empty or part-filled.
if (-not $sawTest) { $refuse += "there is no 'test' check on the latest commit yet" }

if ($refuse.Count -gt 0) {
    Write-Host "NOT MERGED, because:" -ForegroundColor Red
    foreach ($r in $refuse) { Write-Host "  - $r" -ForegroundColor Red }
    exit 1
}

Write-Host 'Every check has passed.' -ForegroundColor Green
if ($CheckOnly) { Write-Host 'Check only: nothing merged.'; exit 0 }

# The commit that was checked is the commit that gets merged.
gh pr merge $Number --merge --admin --match-head-commit $pr.headRefOid
if ($LASTEXITCODE -ne 0) { Write-Host 'gh refused the merge.' -ForegroundColor Red; exit 1 }

$after = Get-Pr
if ($after.state -ne 'MERGED') {
    Write-Host "gh reported no error, but the PR is $($after.state). Keep the branch." -ForegroundColor Red
    exit 1
}
Write-Host "MERGED into $base." -ForegroundColor Green
exit 0
