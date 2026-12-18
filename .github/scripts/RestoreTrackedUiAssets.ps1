# Restore repository-owned UI source after external packages have been unpacked.
# Keep this entry point ASCII-only so Windows PowerShell 5.1 can read it without a BOM.
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$OutputEncoding = [Text.UTF8Encoding]::new($false)

$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$uiPathspecs = @(
    ':(glob)KillChordUnity/Assets/**/*.uxml',
    ':(glob)KillChordUnity/Assets/**/*.uxml.meta',
    ':(glob)KillChordUnity/Assets/**/*.uss',
    ':(glob)KillChordUnity/Assets/**/*.uss.meta'
)

# HEAD is the commit selected by actions/checkout, not a moving remote branch.
# Restore even paths left sparse in a reused runner workspace.
& git -C $projectRoot -c core.longpaths=true restore --source=HEAD --worktree --ignore-skip-worktree-bits -- @uiPathspecs
if ($LASTEXITCODE -ne 0) {
    throw "Failed to restore tracked UI assets from HEAD (exit $LASTEXITCODE)."
}

$trackedUiPaths = @(& git -C $projectRoot -c core.quotepath=false ls-files -- @uiPathspecs)
if ($LASTEXITCODE -ne 0 -or $trackedUiPaths.Count -eq 0) {
    throw 'Failed to enumerate tracked UI assets.'
}

foreach ($relativePath in $trackedUiPaths) {
    $fullPath = Join-Path $projectRoot $relativePath
    if (-not [IO.File]::Exists($fullPath)) {
        throw "Tracked UI asset is missing after restore: $relativePath"
    }
}

Write-Host "Restored and verified $($trackedUiPaths.Count) tracked UI source/meta files from HEAD."

# The asset submodule is the source of truth for files it tracks. The Google Drive packages are an
# older export (for example, CRIWARE code before the Unity 6.4+ EntityId fix), so put the submodule's
# own files back. Files that only the packages provide are left in place.
$assetRoot = Join-Path $projectRoot 'KillChordUnity/Assets/AssetStoreTools'
if (-not (Test-Path -LiteralPath (Join-Path $assetRoot '.git'))) {
    Write-Host 'Asset submodule is not checked out; skipping its restore.'
    exit 0
}

$changedAssets = @(& git -C $assetRoot -c core.longpaths=true -c core.quotepath=false diff --name-only)
if ($LASTEXITCODE -ne 0) {
    throw "Failed to list changed files in the asset submodule (exit $LASTEXITCODE)."
}
if ($changedAssets.Count -gt 0) {
    & git -C $assetRoot -c core.longpaths=true restore --source=HEAD --worktree -- .
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to restore the asset submodule from its commit (exit $LASTEXITCODE)."
    }
}

$remainingAssets = @(& git -C $assetRoot -c core.longpaths=true -c core.quotepath=false diff --name-only)
if ($LASTEXITCODE -ne 0 -or $remainingAssets.Count -gt 0) {
    # Line-ending normalization can keep some files listed even after a restore; report them and go on.
    Write-Host "::warning::Asset submodule still lists $($remainingAssets.Count) changed files after restore."
}

Write-Host "Restored $($changedAssets.Count) asset submodule files overwritten by external packages."
