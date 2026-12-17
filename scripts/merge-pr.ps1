# The script lives in core/ so YWC and IWC share one copy (core/scripts/merge-pr.ps1).
# Same arguments: <PR number> [-CheckOnly] [-ContributorApproved].
& (Join-Path $PSScriptRoot '..\core\scripts\merge-pr.ps1') @args
exit $LASTEXITCODE
