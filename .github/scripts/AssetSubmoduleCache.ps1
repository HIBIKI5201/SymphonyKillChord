<#
.SYNOPSIS
    ランナーに残る素材サブモジュール（AssetStoreTools）の取得結果を使い回し、古い履歴データを片付けます。
.DESCRIPTION
    actions/checkout は同じコミットでも履歴データ（約6.5GB）を取り直し、前の pack を消さないため、ビルドのたびに容量が減る。
    - Prepare: 中断したダウンロードの残り（tmp_*）を消す。必要なコミットが全部そろっていれば、その内容へ戻して
      ready=true を出力する。呼び出し側はこのとき checkout を飛ばす。確かめられないときは ready=false にして取り直す。
    - Cleanup: 今のコミットに必要なオブジェクトを持つ pack だけを残し、ほかの pack を消す。失敗してもビルドは止めない。
#>
param(
    [Parameter(Mandatory)][ValidateSet('Prepare', 'Cleanup')][string]$Mode,
    [Parameter(Mandatory)][string]$Path,
    [string]$Sha,
    # 消す対象を表示するだけで、変更しない。
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
# git の標準入力へハッシュを渡すとき、BOM が付かないようにする（Windows PowerShell は InputEncoding も見る）。
[Console]::InputEncoding = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)

# git を対象のリポジトリで実行し、失敗したら例外にする。
function Invoke-RepoGit {
    $PreviousPreference = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $Output = & git -c core.longpaths=true -C $Path @args
        if ($LASTEXITCODE -ne 0) { throw "git $($args[0]) が終了コード $LASTEXITCODE で終了しました。" }
        return $Output
    } finally {
        $ErrorActionPreference = $PreviousPreference
    }
}

# コミットに必要なオブジェクトのハッシュを集める。
function Get-RequiredObjects([string]$Commit) {
    $Required = New-Object 'System.Collections.Generic.HashSet[string]'
    foreach ($Line in (Invoke-RepoGit rev-list --objects $Commit)) { [void]$Required.Add($Line.Substring(0, 40)) }
    return , $Required
}

# pack の索引（version 2）から、入っているオブジェクトのハッシュを読む。
function Get-PackObjects([string]$IndexPath) {
    $Bytes = [System.IO.File]::ReadAllBytes($IndexPath)
    $Magic = [System.BitConverter]::ToString($Bytes, 0, 8)
    if ($Magic -ne 'FF-74-4F-63-00-00-00-02') { throw "pack の索引の形式が想定と違います: $IndexPath" }
    $CountOffset = 8 + 255 * 4
    $Count = ([int]$Bytes[$CountOffset] -shl 24) -bor ([int]$Bytes[$CountOffset + 1] -shl 16) -bor
        ([int]$Bytes[$CountOffset + 2] -shl 8) -bor [int]$Bytes[$CountOffset + 3]
    $Names = [System.BitConverter]::ToString($Bytes, 8 + 256 * 4, $Count * 20).Replace('-', '').ToLowerInvariant()
    $Objects = New-Object 'System.Collections.Generic.HashSet[string]'
    for ($Index = 0; $Index -lt $Count; $Index++) { [void]$Objects.Add($Names.Substring($Index * 40, 40)) }
    return , $Objects
}

function Remove-CacheFile([System.IO.FileInfo]$File) {
    Write-Host "[INFO]: 削除$(if ($DryRun) { '（確認のみ）' }): $($File.Name) ($([Math]::Round($File.Length / 1GB, 2)) GB)"
    if (-not $DryRun) { Remove-Item -LiteralPath $File.FullName -Force }
}

# 同じランナーのビルドは同時に1つだけなので、残っている tmp_* は中断した取得の残り。
function Remove-PartialDownloads {
    foreach ($File in @(Get-ChildItem -LiteralPath $PackDir -Filter 'tmp_*' -File -Force)) { Remove-CacheFile $File }
}

# 対象のフォルダ自身がリポジトリでないと、git が親のリポジトリを操作してしまうため、必ず先に確かめる。
$GitDir = Join-Path $Path '.git'
$PackDir = Join-Path (Join-Path $GitDir 'objects') 'pack'
$HasRepository = (Test-Path -LiteralPath $GitDir -PathType Container) -and (Test-Path -LiteralPath $PackDir -PathType Container)

if ($Mode -eq 'Prepare') {
    $Ready = $false
    try {
        if (-not $HasRepository) {
            Write-Host '[INFO]: 取得済みの素材サブモジュールが無いため、新しく取得します。'
        } else {
            Remove-PartialDownloads
            $Known = @($Sha | & git -C $Path cat-file --batch-check)
            if ($Known.Count -eq 0 -or $Known[0] -notmatch '^[0-9a-f]{40} commit ') {
                Write-Host "[INFO]: $Sha は未取得のため、取得します。"
            } else {
                $Missing = @((Get-RequiredObjects $Sha) | & git -C $Path cat-file --batch-check | Where-Object { $_ -match ' missing$' })
                if ($LASTEXITCODE -ne 0 -or $Missing.Count -gt 0) {
                    Write-Host "[INFO]: 取得済みのデータが欠けているため（$($Missing.Count)件）、取得し直します。"
                } else {
                    if (-not $DryRun) { Invoke-RepoGit checkout --force --detach --quiet $Sha | Out-Null }
                    $Ready = $true
                    Write-Host "[OK]: 素材サブモジュール $Sha は取得済みのため、ダウンロードを省きます。"
                }
            }
        }
    } catch {
        Write-Host "::warning::取得済みの素材サブモジュールを使えないため、取得し直します: $_"
        $Ready = $false
    }
    if ($env:GITHUB_OUTPUT) { "ready=$($Ready.ToString().ToLowerInvariant())" | Add-Content -Path $env:GITHUB_OUTPUT }
    exit 0
}

try {
    if (-not $HasRepository) {
        Write-Host '[INFO]: 素材サブモジュールのリポジトリが無いため、片付けを省きます。'
        exit 0
    }
    Remove-PartialDownloads
    $Remaining = Get-RequiredObjects 'HEAD'
    $Unused = @()
    # 新しい pack から順に、まだ足りないオブジェクトを持つものだけを残す。
    foreach ($Index in @(Get-ChildItem -LiteralPath $PackDir -Filter 'pack-*.idx' -File -Force | Sort-Object LastWriteTimeUtc -Descending)) {
        $Before = $Remaining.Count
        $Remaining.ExceptWith((Get-PackObjects $Index.FullName))
        $BaseName = [System.IO.Path]::GetFileNameWithoutExtension($Index.Name)
        if ($Remaining.Count -eq $Before -and -not (Test-Path -LiteralPath (Join-Path $PackDir "$BaseName.keep"))) { $Unused += $BaseName }
    }
    if ($Remaining.Count -gt 0) {
        # pack の外にもオブジェクトがある。消してよいか確かめきれないので何もしない。
        Write-Host "[INFO]: pack に無いオブジェクトが $($Remaining.Count)件あるため、古い pack の片付けを省きます。"
        exit 0
    }
    foreach ($BaseName in $Unused) {
        # 途中で失敗しても壊れた pack を参照しないよう、索引（.idx）を先に消す。
        $Files = @(Get-ChildItem -LiteralPath $PackDir -Filter "$BaseName.*" -File -Force | Sort-Object { $_.Extension -ne '.idx' })
        foreach ($File in $Files) { Remove-CacheFile $File }
    }
    if ($Unused.Count -gt 0 -and -not $DryRun) {
        # 消した古いコミットへの参照（reflog と shallow の記録）も消す。
        Invoke-RepoGit reflog expire --expire=now --all | Out-Null
        Invoke-RepoGit prune --expire=now | Out-Null
    }
    Write-Host "[OK]: 素材サブモジュールの古い pack を $($Unused.Count)個片付けました。"
} catch {
    Write-Host "::warning::素材サブモジュールの古い履歴データを片付けられませんでした（ビルドは続けます）: $_"
}
exit 0
