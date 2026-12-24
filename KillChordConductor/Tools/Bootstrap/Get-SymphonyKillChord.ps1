# はじめての PC に、Unity プロジェクトを除いた軽い形でリポジトリを取り、KillChord Conductor を開く。
#
# クローンする前に動かすので、このファイルだけで動く（リポジトリの中のほかのファイルを読まない）。
#   irm https://raw.githubusercontent.com/HIBIKI5201/SymphonyKillChord/develop/KillChordConductor/Tools/Bootstrap/Get-SymphonyKillChord.ps1 | iex
#   または Get-SymphonyKillChord.bat をダブルクリックする。
#
# 1. 履歴だけを取る（Partial Clone。ファイルの中身は、出すときに要る分だけ取る）
# 2. KillChordUnity 以外のフォルダを出す（Sparse Checkout。サブモジュールはまだ取らない）
# 3. KillChord Conductor を開く。続きは「はじめの設定」で、役職とモジュールを選ぶ
#
# iex で動くよう BOM を付けない。そのため powershell -File では文字が化ける（.bat は UTF-8 と決めて読む）。
# iex の中の exit は、使っている人のウィンドウごと閉じるので使わない。
# macOS / Linux 用の Get-SymphonyKillChord.command と同じ手順にそろえる。
param(
    # 作る場所（この中に SymphonyKillChord フォルダを作る）。省くと聞く。
    [string]$Parent = '',
    [string]$Url = 'https://github.com/HIBIKI5201/SymphonyKillChord.git',
    # アプリを開かずに終える。
    [switch]$NoLaunch
)

function Get-SymphonyKillChord([string]$Parent, [string]$Url, [bool]$Launches) {
    $folderName = 'SymphonyKillChord'
    # 途中で止まったクローンに付けておく印。次に動かしたとき、続きから始める。
    $incompleteKey = 'killchord.bootstrapIncomplete'
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)

    function Stop-WithMessage([string]$Message) { Write-Host "[Error] $Message" -ForegroundColor Red }

    if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
        Stop-WithMessage 'git が見つかりません。https://git-scm.com/download/win から Git for Windows を入れて、もう一度動かしてください。'
        return
    }
    $versionText = "$(& git --version)"
    if ($versionText -notmatch '(\d+)\.(\d+)' -or [version]$Matches[0] -lt [version]'2.35') {
        Stop-WithMessage "git が古すぎます（$versionText）。2.35 以降の Git for Windows を入れて、もう一度動かしてください。"
        return
    }

    # Unity のビルドや一部のツールが、日本語や空白を含むパスの解決に失敗するため、そうでない場所を勧める。
    $badPathPattern = '[^\x21-\x7E]'
    if (-not $Parent) {
        $default = [Environment]::GetFolderPath('UserProfile')
        if ($default -match $badPathPattern) { $default = Join-Path $env:SystemDrive '\KillChord' }
        Write-Host "どのフォルダの中に $folderName を作りますか？（日本語や空白を含まない場所）"
        $Parent = Read-Host "場所 [$default]"
        if (-not $Parent) { $Parent = $default }
    }
    $Parent = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Parent.Trim().Trim('"'))
    if ($Parent -match $badPathPattern) {
        Stop-WithMessage "場所に日本語か空白が含まれています（$Parent）。Unity のビルドなどが失敗するので、ほかの場所で、もう一度動かしてください。"
        return
    }
    $target = Join-Path $Parent $folderName

    $isResuming = $false
    if ((Test-Path -LiteralPath $target) -and @(Get-ChildItem -LiteralPath $target -Force).Count -gt 0) {
        if (Test-Path -LiteralPath (Join-Path $target '.git')) { $isResuming = "$(& git -C $target config --local --get $incompleteKey)" -eq 'true' }
        if (-not $isResuming) {
            Stop-WithMessage "$target は、もうあります。何も変えていません。クローン済みなら、その中の KillChordConductor.exe を開き、「モジュール」で入れるものを選んでください。"
            return
        }
        Write-Host '前に途中で止まった取得の続きから始めます。'
    }
    else {
        New-Item -ItemType Directory -Force -Path $Parent | Out-Null
        Write-Host '1/3 履歴を取っています...'
        & git clone --filter=blob:none --no-checkout -c core.longpaths=true -c "$incompleteKey=true" -- $Url $target
        if ($LASTEXITCODE -ne 0) { Stop-WithMessage 'クローンできませんでした。上に出た git のエラーとネットワークを確かめて、もう一度動かしてください。'; return }
    }

    Write-Host '2/3 Unity プロジェクト以外のファイルを出しています...'
    # 外すのは KillChordUnity だけ。ほかはルート直下のフォルダをすべて出す（conductor modules apply と同じ決まり）。
    $folders = @(& git -C $target -c core.quotepath=off ls-tree -d HEAD |
        Where-Object { $_ -match '^\d+ tree ' } | ForEach-Object { ($_ -split "`t", 2)[1] } | Where-Object { $_ -ne 'KillChordUnity' })
    if ($folders.Count -eq 0) { Stop-WithMessage 'フォルダの一覧を読めませんでした。もう一度動かしてください。'; return }
    & git -C $target sparse-checkout set --cone @folders
    if ($LASTEXITCODE -eq 0) {
        if ($isResuming) { & git -C $target checkout --force } else { & git -C $target checkout }
    }
    if ($LASTEXITCODE -ne 0) { Stop-WithMessage 'ファイルを出せませんでした。上に出た git のエラーを確かめて、もう一度動かしてください（続きから始めます）。'; return }
    & git -C $target config --local submodule.recurse true
    & git -C $target config --local --unset $incompleteKey

    Write-Host "3/3 取得しました: $target" -ForegroundColor Green
    Write-Host 'GitHub Desktop・SourceTree・Fork などでは、このフォルダを「既存のリポジトリ」として足してください。'
    $app = Join-Path $target 'KillChordConductor.exe'
    if ($Launches -and (Test-Path -LiteralPath $app)) {
        Write-Host 'KillChord Conductor を開きます。「はじめの設定」で、役職と入れるモジュールを選んでください。'
        Start-Process -FilePath $app -WorkingDirectory $target
    }
    else {
        Write-Host "続きは $app を開き、「はじめの設定」で、役職と入れるモジュールを選んでください。"
    }
}

Get-SymphonyKillChord -Parent $Parent -Url $Url -Launches (-not $NoLaunch)
