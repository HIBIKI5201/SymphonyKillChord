<#
.SYNOPSIS
    クローン後の初期セットアップを行う。

.DESCRIPTION
    Unity を開く前に、次を確かめて、直せるものは直す。
    - クローン先のパス（日本語・空白が無いか）とフォルダ名（SymphonyKillChord か）
    - git の設定（submodule.recurse / core.longpaths）
    - サブモジュールの取得（閲覧権限が無ければ招待を頼むよう案内する）
      project-setup.json の RequiredSubmodules にあるものだけ必須。ほかは取れなくても警告に留める
      KillChord Conductor の「モジュール」で選んでいないものは取らない（まだ選んでいなければ、すべて取る）
    - Unity エディタのバージョンと Android Build Support
    - Unity CLI（unity コマンド。無ければ公式のスクリプトで入れる）
    - 構成変更（2026-11-30。Unity プロジェクトを KillChordUnity/ へ移した）前の場所に残った
      Library などの生成物・サブモジュールの作業フォルダ・ビルド成果物を新しい場所へ移し、要らないものを消す
    - 秘密情報を前の場所（KillChordUnity/UserSettings/KillChord・SinfoniaOperator）から Secrets/secrets.json へ移す
    Unity プロジェクトを入れていない（KillChordUnity が無い）ときは、Unity についての確認・移行・記録を飛ばす。
    必須の項目がすべて通ったら、KillChordUnity/UserSettings/KillChord/ProjectSetupState.json に記録する。
    Unity はこの記録を起動時に読み、無ければ警告ウィンドウを出す。
    手順を増やしたら project-setup.json の SetupVersion を上げる。既存のメンバーにも再実行を促せる。
    macOS / Linux 用の Setup-Project.sh（入口は Setup.command）も同じ手順にそろえる。

.PARAMETER Check
    確認だけを行い、何も変更しない。

.EXAMPLE
    ./KillChordConductor/Tools/ProjectSetup/Setup-Project.ps1
    ./KillChordConductor/Tools/ProjectSetup/Setup-Project.ps1 -Check
#>
[CmdletBinding()]
param(
    [switch]$Check
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)

# このファイルは KillChordConductor\Tools\ProjectSetup にある。Unity プロジェクトはルート直下の KillChordUnity。
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$UnityProject = Join-Path $RepoRoot 'KillChordUnity'
$Config = Get-Content (Join-Path $PSScriptRoot 'project-setup.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$StatePath = Join-Path $UnityProject 'UserSettings\KillChord\ProjectSetupState.json'
$Results = New-Object System.Collections.Generic.List[object]

# 状態: OK / Fixed（直した）/ Warn（推奨）/ Info（役職によって必要）/ Error（必須で未完了）
function Add-Result([string]$Name, [string]$Status, [string]$Message) {
    $Results.Add([pscustomobject]@{ Name = $Name; Status = $Status; Message = $Message })
    $color = switch ($Status) {
        'OK' { 'Green' } 'Fixed' { 'Cyan' } 'Warn' { 'Yellow' } 'Info' { 'Gray' } default { 'Red' }
    }
    Write-Host ("[{0,-5}] {1}: {2}" -f $Status, $Name, $Message) -ForegroundColor $color
}

# git をリポジトリのルートで実行し、終了コードと出力を返す。
function Invoke-Git([string[]]$Arguments) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    $output = & git -C $RepoRoot @Arguments 2>&1 | ForEach-Object { "$_" }
    $code = $LASTEXITCODE
    $ErrorActionPreference = $previous
    return [pscustomobject]@{ ExitCode = $code; Output = ($output -join "`n").Trim() }
}

Write-Host "Symphony Kill Chord プロジェクトセットアップ（SetupVersion $($Config.SetupVersion)）"
if ($Check) { Write-Host '確認だけを行います（-Check）。何も変更しません。' }
Write-Host "リポジトリ: $RepoRoot"
Write-Host ''

# --- git -------------------------------------------------------------------
if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    Add-Result 'git' 'Error' 'git が見つかりません。Git for Windows を入れてから再実行してください。'
    exit 1
}

# --- クローン先のパス ------------------------------------------------------
# Unity のビルドや一部のツールが、日本語や空白を含むパスの解決に失敗するため。
if ($RepoRoot -match '[^\x21-\x7E\\:]') {
    Add-Result 'クローン先のパス' 'Warn' "日本語か空白が含まれています（$RepoRoot）。ビルドやツールが失敗する原因になるので、英数字だけのパスへクローンし直すことを勧めます。"
}
else {
    Add-Result 'クローン先のパス' 'OK' $RepoRoot
}

# --- クローン先のフォルダ名 ------------------------------------------------
# Unity と IDE はフォルダ名からソリューション（<フォルダ名>.slnx）を作る。
# 名前が違うと別名のソリューションができ、誤ってコミットされて二重になるため、名前を揃える。
$folderName = Split-Path $RepoRoot -Leaf
$expectedFolderName = $Config.RepositoryFolderName
if ($folderName -ceq $expectedFolderName) {
    Add-Result 'クローン先のフォルダ名' 'OK' $folderName
}
else {
    Add-Result 'クローン先のフォルダ名' 'Error' "フォルダ名が '$folderName' です。Unity と IDE を閉じてから、フォルダ名を '$expectedFolderName' に変えてください（変えたあと、古い名前の .sln / .slnx は消してよい）。"
}

# --- git の設定 ------------------------------------------------------------
# submodule.recurse: pull や checkout のときにサブモジュールも追従させる。
# core.longpaths: Windows で 260 文字を超えるパスを扱えるようにする。
$gitSettings = [ordered]@{ 'submodule.recurse' = 'true'; 'core.longpaths' = 'true' }
foreach ($key in $gitSettings.Keys) {
    $expected = $gitSettings[$key]
    $current = (Invoke-Git @('config', '--local', '--get', $key)).Output
    if ($current -eq $expected) {
        Add-Result "git config $key" 'OK' $expected
    }
    elseif ($Check) {
        Add-Result "git config $key" 'Error' "未設定です（現在: '$current'）。"
    }
    else {
        [void](Invoke-Git @('config', '--local', $key, $expected))
        Add-Result "git config $key" 'Fixed' "$expected に設定しました。"
    }
}

# --- 選んだモジュール ------------------------------------------------------
# 何を入れるかは KillChord Conductor の「モジュール」（conductor modules）で選び、この PC の設定に残る。
# 選んだことが無ければ $null（すべて取る）。選択はこの PC で1つなので、Unity は設定ではなく、実際にあるかで見分ける。
$hasUnity = Test-Path -LiteralPath (Join-Path $UnityProject 'ProjectSettings\ProjectVersion.txt')
function Get-SelectedModules {
    $settingsPath = $env:KILLCHORD_CONDUCTOR_SETTINGS
    if (-not $settingsPath -and $env:LOCALAPPDATA) { $settingsPath = Join-Path $env:LOCALAPPDATA 'KillChordConductor\settings.json' }
    if (-not $settingsPath -or -not (Test-Path -LiteralPath $settingsPath)) { return $null }
    try { $value = (Get-Content -LiteralPath $settingsPath -Raw -Encoding UTF8 | ConvertFrom-Json).modules }
    catch { return $null }
    if (-not $value) { return $null }
    return @("$value" -split ',' | ForEach-Object { $_.Trim() })
}
$selectedModules = Get-SelectedModules
$modules = (Get-Content -LiteralPath (Join-Path $RepoRoot 'KillChordConductor\modules.json') -Raw -Encoding UTF8 | ConvertFrom-Json).modules
function Test-SubmoduleWanted([string]$Path) {
    if ($Path.StartsWith('KillChordUnity/')) { return $hasUnity }
    if ($null -eq $selectedModules) { return $true }
    $module = $modules | Where-Object { $_.kind -eq 'submodule' -and $_.path -eq $Path } | Select-Object -First 1
    return (-not $module) -or ($selectedModules -contains $module.id)
}

# --- サブモジュール --------------------------------------------------------
$submodulePaths = (Invoke-Git @('config', '-f', '.gitmodules', '--get-regexp', '^submodule\..*\.path$')).Output -split "`n" |
    Where-Object { $_ } | ForEach-Object { ($_ -split ' ', 2)[1] }
# 必須でないもの（サウンドの元データ・プロジェクト ドキュメントの写し）は、閲覧権限が無い役職でも作業できるので警告に留める。
$requiredSubmodules = @($Config.RequiredSubmodules | Where-Object { $_ })
function Get-SubmoduleFailureStatus([string]$Path) {
    if ($requiredSubmodules.Count -eq 0 -or $requiredSubmodules -contains $Path) { return 'Error' }
    return 'Warn'
}
foreach ($path in $submodulePaths) {
    $failureStatus = Get-SubmoduleFailureStatus $path
    $optionalNote = if ($failureStatus -eq 'Warn') { '必須ではないので、このまま作業できます。' } else { '' }
    $status = (Invoke-Git @('submodule', 'status', '--', $path)).Output
    $fullPath = Join-Path $RepoRoot $path
    $hasContent = (Test-Path $fullPath) -and ((Get-ChildItem $fullPath -Force | Measure-Object).Count -gt 0)
    if ($status -and -not $status.StartsWith('-') -and $hasContent) {
        Add-Result "サブモジュール $path" 'OK' '取得済みです。'
        continue
    }
    if (-not (Test-SubmoduleWanted $path)) {
        Add-Result "サブモジュール $path" 'Info' '入れないと選んだので、取りません（KillChord Conductor の「モジュール」で変えられます）。'
        continue
    }
    if ($Check) {
        Add-Result "サブモジュール $path" $failureStatus "まだ取得していません。$optionalNote"
        continue
    }

    # プロジェクト ドキュメントのように本体の記録を気にせず最新を読むもの（ignore = all）は、ブランチの最新を取る。
    $name = (Invoke-Git @('config', '-f', '.gitmodules', '--get-regexp', '^submodule\..*\.path$')).Output -split "`n" |
        Where-Object { $_ -match " $([regex]::Escape($path))$" } | ForEach-Object { ($_ -split ' ', 2)[0] -replace '\.path$', '' }
    $ignore = (Invoke-Git @('config', '-f', '.gitmodules', '--get', "$name.ignore")).Output
    $arguments = @('submodule', 'update', '--init', '--recursive')
    if ($ignore -eq 'all') { $arguments += @('--remote', '--depth', '1') }
    $arguments += @('--', $path)

    # 大きなサブモジュールは時間がかかるので、git の進捗表示をそのまま見せる。
    Write-Host "  $path を取得しています..."
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    & git -C $RepoRoot @arguments
    $exitCode = $LASTEXITCODE
    $ErrorActionPreference = $previous
    if ($exitCode -eq 0) {
        Add-Result "サブモジュール $path" 'Fixed' '取得しました。'
    }
    else {
        Add-Result "サブモジュール $path" $failureStatus "取得できませんでした。上に出た git のエラーを確認してください。認証や「Repository not found」のエラーなら、非公開リポジトリの閲覧権限がありません。必要ならリードに GitHub の招待を頼んでください。$optionalNote"
    }
}

# --- 構成変更前の場所に残ったものの移行 --------------------------------------
# 2026-11-30 に Unity プロジェクトをリポジトリのルートから KillChordUnity/ へ移した。
# git pull では Git の管理外のもの（Library など）とサブモジュールの作業フォルダが元の場所に残る。
# ここで新しい場所へ移し、要らなくなったものを消して、pull のあと Setup.bat 1回で移行が終わるようにする。
# サブモジュールは上の手順で新しい場所へ取り出してあるので、古い作業フォルダは中身を突き合わせて片付ける。
function Test-HasItems([string]$Path) {
    return (Test-Path -LiteralPath $Path) -and ((Get-ChildItem -LiteralPath $Path -Force -ErrorAction SilentlyContinue | Measure-Object).Count -gt 0)
}

# フォルダを丸ごと消す。Library は深いパスを含むので、長いパスでも消せる rd を使う。
function Remove-Tree([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return $true }
    if ((Get-Item -LiteralPath $Path -Force).PSIsContainer) {
        & cmd.exe /d /c rd /s /q "\\?\$Path" 2>$null | Out-Null
    }
    else {
        Remove-Item -LiteralPath $Path -Force -ErrorAction SilentlyContinue
    }
    return -not (Test-Path -LiteralPath $Path)
}

function Test-SameFile([System.IO.FileInfo]$Old, [string]$NewPath) {
    $new = Get-Item -LiteralPath $NewPath -Force
    if ($new.PSIsContainer -or $Old.Length -ne $new.Length) { return $false }
    return (Get-FileHash -LiteralPath $Old.FullName -Algorithm MD5).Hash -eq (Get-FileHash -LiteralPath $NewPath -Algorithm MD5).Hash
}

# 古いフォルダの中身を新しいフォルダへ寄せる。新しい側に無いものは移し、同じものは捨て、
# 中身が違うものは消さずに退避フォルダへ移す。最後に古いフォルダを消す。.git（サブモジュールの印）は移さない。
$script:MigrationBackup = Join-Path $RepoRoot ('Build\MigrationBackup\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$script:BackedUp = New-Object System.Collections.Generic.List[string]
function Merge-Tree([string]$Old, [string]$New, [string]$Relative) {
    if (-not (Test-Path -LiteralPath $New)) {
        New-Item -ItemType Directory -Force (Split-Path $New) | Out-Null
        Move-Item -LiteralPath $Old -Destination $New
        return
    }
    foreach ($item in Get-ChildItem -LiteralPath $Old -Force) {
        if ($item.Name -eq '.git') { continue }
        $destination = Join-Path $New $item.Name
        $childRelative = Join-Path $Relative $item.Name
        if ($item.PSIsContainer) {
            Merge-Tree $item.FullName $destination $childRelative
        }
        elseif (-not (Test-Path -LiteralPath $destination)) {
            Move-Item -LiteralPath $item.FullName -Destination $destination
        }
        elseif (-not (Test-SameFile $item $destination)) {
            $backup = Join-Path $script:MigrationBackup $childRelative
            New-Item -ItemType Directory -Force (Split-Path $backup) | Out-Null
            Move-Item -LiteralPath $item.FullName -Destination $backup
            $script:BackedUp.Add($childRelative)
        }
    }
    Remove-Tree $Old | Out-Null
}

# 作り直せるキャッシュ。新しい場所に無ければ移し（Library の作り直しは1時間ほどかかる）、あれば古い方を消す。
$legacyCaches = @('Library', 'Temp', 'Logs', 'obj')
# Unity プロジェクトの中身。新しい場所へ寄せる（UserSettings には各自の秘密情報、Packages には Hot Reload などがある）。
# プロファイラ・メモリの記録や、ツールの出力（.uloop・.utmp）も Unity プロジェクトの横に出るので一緒に寄せる。
$legacyProjectFolders = @('UserSettings', 'Assets', 'Packages', 'ProjectSettings', 'UIElementsSchema',
    '.uloop', '.utmp', 'MemoryCaptures', 'ProfilerCaptures', 'Recordings', 'ExportedPackages')
# 古い場所のサブモジュール。新しい場所に取り出せているときだけ片付ける。
$legacySubmodules = [ordered]@{ 'Assets\AssetStoreTools' = 'KillChordUnity/Assets/AssetStoreTools'; 'Sound\CRIAtomCraft' = 'KillChordCRI' }
# 開発ツールの古い場所。Git の管理するファイルが無ければ、残っているのは生成物（ビルド出力・__pycache__ など）なので消す。
$legacyToolFolders = @('Conductor', 'scripts', 'PowerShell', 'RoslynAnalyzers', 'Sound', 'BuildRunner')

# ルートに Unity・IDE が書き出していたプロジェクトファイル。今は KillChordUnity に出る。
# ルートのソリューション（SymphonyKillChord.sln / .slnx）は Unity 以外のコードもまとめて開くために残す。
function Get-LegacyProjectFiles {
    Get-ChildItem -LiteralPath $RepoRoot -File -Force -ErrorAction SilentlyContinue | Where-Object {
        ($_.Name -like '*.csproj' -or $_.Name -like '*.csproj.user' -or $_.Name -like '*.sln' -or $_.Name -like '*.slnx') -and
        $_.BaseName -ne 'SymphonyKillChord' -and -not (Invoke-Git @('ls-files', '--', $_.Name)).Output
    }
}

function Get-LegacyLeftovers {
    $names = @()
    foreach ($name in ($legacyCaches + $legacyProjectFolders + @('Builds'))) {
        if (Test-Path -LiteralPath (Join-Path $RepoRoot $name)) { $names += $name }
    }
    foreach ($name in $legacyToolFolders) {
        $path = Join-Path $RepoRoot $name
        if ((Test-Path -LiteralPath $path) -and -not (Invoke-Git @('ls-files', '--', $name)).Output) { $names += $name }
    }
    $names += @(Get-LegacyProjectFiles | ForEach-Object { $_.Name })
    return $names
}

# Unity は開いている間だけ UnityLockfile を掴む。強制終了などで残っただけのファイルは、使用中と数えない。
function Test-FileInUse([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return $false }
    try {
        [IO.File]::Open($Path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None).Dispose()
        return $false
    }
    catch { return $true }
}

$leftovers = @(Get-LegacyLeftovers)
$unityRunning = (Test-FileInUse (Join-Path $RepoRoot 'Temp\UnityLockfile')) -or
    (Test-FileInUse (Join-Path $UnityProject 'Temp\UnityLockfile'))
$runnerRunning = [bool](Get-Process -Name 'Runner.Listener', 'Runner.Worker' -ErrorAction SilentlyContinue)

if ($leftovers.Count -eq 0) {
    Add-Result '構成変更の移行' 'OK' '古い場所に残っているものはありません。'
}
elseif (-not $hasUnity) {
    Add-Result '構成変更の移行' 'Info' "古い場所に残っていますが（$($leftovers -join ', ')）、移す先の Unity プロジェクトを入れていないので、何もしません。"
}
elseif ($Check) {
    Add-Result '構成変更の移行' 'Error' "古い場所に残っています（$($leftovers -join ', ')）。Unity を閉じて Setup.bat を実行すると、移して片付けます。"
}
elseif ($unityRunning) {
    Add-Result '構成変更の移行' 'Error' 'Unity が開いています（Temp\UnityLockfile が使われています）。Unity を閉じてから、もう一度実行してください。'
}
elseif ($runnerRunning -and (Test-HasItems (Join-Path $RepoRoot 'BuildRunner'))) {
    Add-Result '構成変更の移行' 'Error' 'ビルドランナーが動いています。ランナーのウィンドウを閉じてから、もう一度実行してください。'
}
else {
    Write-Host '  構成変更前の場所に残ったものを移しています（サブモジュールの突き合わせに数分かかることがあります）...'

    foreach ($name in $legacyCaches) {
        $old = Join-Path $RepoRoot $name
        if (-not (Test-Path -LiteralPath $old)) { continue }
        $new = Join-Path $UnityProject $name
        if (Test-Path -LiteralPath $new) {
            if (Remove-Tree $old) { Add-Result "移行 $name" 'Fixed' "新しい場所にあるので、古い $old を消しました。" }
            else { Add-Result "移行 $name" 'Error' "$old を消せませんでした。開いているアプリを閉じて、もう一度実行してください。" }
            continue
        }
        Move-Item -LiteralPath $old -Destination $new
        Add-Result "移行 $name" 'Fixed' "$new へ移しました。"
    }

    # 古いサブモジュールの作業フォルダ。新しい場所に取り出せていれば突き合わせて片付ける。
    # 取り出せていないものは残し、それを含むフォルダ（Assets・Sound）にも手を付けない。
    $keptRoots = @()
    foreach ($oldRelative in $legacySubmodules.Keys) {
        $old = Join-Path $RepoRoot $oldRelative
        if (-not (Test-Path -LiteralPath $old)) { continue }
        $newRelative = $legacySubmodules[$oldRelative]
        $status = Invoke-Git @('submodule', 'status', '--', $newRelative)
        if ($status.ExitCode -ne 0 -or $status.Output -notmatch '^[+U]?[0-9a-f]{40}' -or -not (Test-HasItems (Join-Path $RepoRoot $newRelative))) {
            Add-Result "移行 $oldRelative" 'Warn' "$newRelative を取り出せていないため、古い作業フォルダを残しました（$old）。"
            $keptRoots += ($oldRelative -split '\\')[0]
            continue
        }
        Merge-Tree $old (Join-Path $RepoRoot $newRelative) $oldRelative
        Add-Result "移行 $oldRelative" 'Fixed' "古い作業フォルダを $newRelative と突き合わせて片付けました。"
    }

    foreach ($name in $legacyProjectFolders) {
        $old = Join-Path $RepoRoot $name
        if (-not (Test-Path -LiteralPath $old) -or $keptRoots -contains $name) { continue }
        Merge-Tree $old (Join-Path $UnityProject $name) $name
        Add-Result "移行 $name" 'Fixed' "KillChordUnity\$name へ移しました。"
    }

    # ビルド成果物: Builds\ を Build\ へ寄せる（どちらも Git の管理外）。
    $oldBuilds = Join-Path $RepoRoot 'Builds'
    if (Test-Path -LiteralPath $oldBuilds) {
        Merge-Tree $oldBuilds (Join-Path $RepoRoot 'Build') 'Builds'
        Add-Result '移行 Builds' 'Fixed' 'Build へ移しました。'
    }

    # ビルドランナー: この PC に入れたランナー本体（Git の管理外）を KillChordUnity\BuildRunner へ寄せる。
    $oldRunner = Join-Path $RepoRoot 'BuildRunner'
    if ((Test-Path -LiteralPath $oldRunner) -and -not (Invoke-Git @('ls-files', '--', 'BuildRunner')).Output) {
        Merge-Tree $oldRunner (Join-Path $UnityProject 'BuildRunner') 'BuildRunner'
        Add-Result '移行 BuildRunner' 'Fixed' 'KillChordUnity\BuildRunner へ移しました。ランナーは KillChordUnity\BuildRunner から起動してください。'
    }

    foreach ($name in $legacyToolFolders) {
        $old = Join-Path $RepoRoot $name
        if (-not (Test-Path -LiteralPath $old) -or $keptRoots -contains $name -or (Invoke-Git @('ls-files', '--', $name)).Output) { continue }
        if (Remove-Tree $old) { Add-Result "移行 $name" 'Fixed' "古い場所の生成物を消しました。" }
        else { Add-Result "移行 $name" 'Warn' "$old を消せませんでした。" }
    }

    foreach ($file in Get-LegacyProjectFiles) {
        Remove-Item -LiteralPath $file.FullName -Force
    }

    if ($script:BackedUp.Count -gt 0) {
        Add-Result '移行の退避' 'Warn' "新しい場所と中身が違うファイルが $($script:BackedUp.Count) 件ありました。消さずに $($script:MigrationBackup) へ移しました。要らなければフォルダごと消してください。"
    }
    $remaining = @(Get-LegacyLeftovers | Where-Object { $keptRoots -notcontains $_ })
    if ($remaining.Count -gt 0) {
        Add-Result '構成変更の移行' 'Error' "片付けられなかったものがあります（$($remaining -join ', ')）。開いているアプリを閉じて、もう一度実行してください。"
    }
    elseif ($keptRoots.Count -gt 0) {
        Add-Result '構成変更の移行' 'Warn' "取り出せていないサブモジュールの古い作業フォルダ（$($keptRoots -join ', ')）のほかは、移して片付けました。"
    }
    else {
        Add-Result '構成変更の移行' 'Fixed' '古い場所のものを移し、片付けました。Unity Hub に登録したプロジェクトは、KillChordUnity フォルダを追加し直してください。'
    }
}

# --- 秘密情報 --------------------------------------------------------------
# 秘密情報はリポジトリのルートの Secrets\secrets.json 1つにまとめる（Secrets\README.md）。
# 前の場所に残っていれば移す。中身（値）は表示しない。
$secretsPath = Join-Path $RepoRoot 'Secrets\secrets.json'
$legacySecrets = @(
    (Join-Path $UnityProject 'UserSettings\KillChord\secrets.json'),
    (Join-Path $RepoRoot 'SinfoniaOperator\sinfonia-operator.secrets.json')
) | Where-Object { Test-Path -LiteralPath $_ }
$legacySecrets = @($legacySecrets)
if (Test-Path -LiteralPath $secretsPath) {
    if ($legacySecrets.Count -gt 0) {
        Add-Result '秘密情報' 'Warn' "Secrets\secrets.json を使っています。前の場所のファイル（$($legacySecrets -join ', ')）は読まれないので、中身を確かめて要らなければ消してください。"
    }
    else {
        Add-Result '秘密情報' 'OK' 'Secrets\secrets.json があります。'
    }
}
elseif ($legacySecrets.Count -eq 0) {
    Add-Result '秘密情報' 'Info' 'Secrets\secrets.json がありません。Notion・Google Drive などの連携を使う人は、管理者から受け取って置いてください（Secrets\README.md）。'
}
elseif ($Check) {
    Add-Result '秘密情報' 'Warn' "前の場所にあります（$($legacySecrets[0])）。Setup.bat を実行すると Secrets\secrets.json へ移します。"
}
else {
    New-Item -ItemType Directory -Force (Split-Path $secretsPath) | Out-Null
    Move-Item -LiteralPath $legacySecrets[0] -Destination $secretsPath
    Add-Result '秘密情報' 'Fixed' "$($legacySecrets[0]) を Secrets\secrets.json へ移しました。"
    if ($legacySecrets.Count -gt 1) {
        Add-Result '秘密情報' 'Warn' "前の場所のファイル（$($legacySecrets[1])）も残っています。Secrets\secrets.json に足りないキーがあれば移し、要らなければ消してください。"
    }
}

if ($hasUnity) {
    # --- Unity エディタ --------------------------------------------------------
    $versionText = Get-Content (Join-Path $UnityProject 'ProjectSettings\ProjectVersion.txt') -Raw
    $unityVersion = [regex]::Match($versionText, 'm_EditorVersion:\s*(\S+)').Groups[1].Value
    $unityRevision = [regex]::Match($versionText, 'm_EditorVersionWithRevision:\s*\S+\s*\((\w+)\)').Groups[1].Value
    $hubInstallUri = "unityhub://$unityVersion/$unityRevision"

    # Unity Hub の既定のインストール先（.github\unity-paths.json の editorRoots。CI と同じ）と、
    # Hub で変更したインストール先を探す。unity-paths.json を読めないときは固定のパスを使う。
    $editorRoots = New-Object System.Collections.Generic.List[string]
    $unityPathsFile = Join-Path $RepoRoot '.github\unity-paths.json'
    if (Test-Path -LiteralPath $unityPathsFile) {
        $unityPaths = Get-Content -LiteralPath $unityPathsFile -Raw -Encoding UTF8 | ConvertFrom-Json
        foreach ($root in @($unityPaths.Windows.editorRoots)) { if ($root) { $editorRoots.Add($root) } }
    }
    if ($editorRoots.Count -eq 0) { $editorRoots.Add((Join-Path $env:ProgramFiles 'Unity\Hub\Editor')) }
    $secondaryPathFile = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
    if (Test-Path $secondaryPathFile) {
        $secondary = (Get-Content $secondaryPathFile -Raw | ConvertFrom-Json)
        if ($secondary) { $editorRoots.Add($secondary) }
    }
    $editorPath = $editorRoots | ForEach-Object { Join-Path $_ $unityVersion } |
        Where-Object { Test-Path (Join-Path $_ 'Editor\Unity.exe') } | Select-Object -First 1

    if (-not $editorPath) {
        Add-Result "Unity $unityVersion" 'Error' "インストールされていません（探した場所: $($editorRoots -join ', ')）。Unity Hub で $hubInstallUri を開き、Android Build Support を付けて入れてください。"
    }
    else {
        Add-Result "Unity $unityVersion" 'OK' $editorPath
        # ビルドターゲットが Android なので、ビルドしない役職でも無いとプロジェクトを開いたときに警告が出る。
        if (Test-Path (Join-Path $editorPath 'Editor\Data\PlaybackEngines\AndroidPlayer')) {
            Add-Result 'Android Build Support' 'OK' '入っています。'
        }
        else {
            Add-Result 'Android Build Support' 'Error' "入っていません。Unity Hub の「インストール」で $unityVersion の歯車 →「モジュールを加える」から入れてください。"
        }
    }

    # --- Unity CLI --------------------------------------------------------------
    # AI エージェントが Unity を操作するのに使う（エディタの操作は com.unity.pipeline 経由）。
    # 公式のインストールスクリプトで、ユーザーのフォルダ（%LOCALAPPDATA%\Unity\bin）に入る。
    if (Get-Command unity -ErrorAction SilentlyContinue) {
        Add-Result 'Unity CLI' 'OK' "$(& unity --version 2>$null)"
    }
    elseif ($Check) {
        Add-Result 'Unity CLI' 'Error' '入っていません。'
    }
    else {
        Write-Host '  Unity CLI を入れています...'
        try {
            Invoke-RestMethod 'https://public-cdn.cloud.unity3d.com/hub/prod/cli/install.ps1' | Invoke-Expression
            # インストーラーはユーザーの PATH に足すだけなので、このセッションでも使えるよう読み直す。
            $env:Path = [Environment]::GetEnvironmentVariable('Path', 'User') + ';' + [Environment]::GetEnvironmentVariable('Path', 'Machine')
            if (Get-Command unity -ErrorAction SilentlyContinue) {
                Add-Result 'Unity CLI' 'Fixed' "$(& unity --version 2>$null) を入れました。新しく開いたターミナルから unity コマンドを使えます。"
            }
            else {
                Add-Result 'Unity CLI' 'Error' '入れましたが unity コマンドが見つかりません。ターミナルを開き直してから、もう一度実行してください。'
            }
        }
        catch {
            Add-Result 'Unity CLI' 'Error' "入れられませんでした（$($_.Exception.Message)）。ネットワークを確かめて、もう一度実行してください。"
        }
    }
}
else {
    Add-Result 'Unity プロジェクト' 'Info' '入れていないので、Unity の確認を飛ばします（KillChord Conductor の「モジュール」で入れたあとに、もう一度実行してください）。'
}

# --- 役職によって必要なもの ------------------------------------------------
$sdks = if (Get-Command dotnet -ErrorAction SilentlyContinue) { & dotnet --list-sdks 2>$null } else { @() }
if ($sdks | Where-Object { $_ -match '^10\.' }) {
    Add-Result '.NET SDK 10' 'OK' 'SinfoniaOperator のツールをビルドできます。'
}
else {
    Add-Result '.NET SDK 10' 'Info' 'SinfoniaOperator のツールを自分でビルドするプログラマーだけ必要です。'
}

# --- まとめ ----------------------------------------------------------------
Write-Host ''
$errors = @($Results | Where-Object { $_.Status -eq 'Error' })
if ($errors.Count -gt 0) {
    Write-Host "未完了の必須項目が $($errors.Count) 件あります。上の [Error] の案内に従って直し、もう一度実行してください。" -ForegroundColor Red
    exit 1
}

if (-not $hasUnity) {
    Write-Host 'セットアップは完了しています。KillChordConductor.exe を開いてください。' -ForegroundColor Green
    exit 0
}

if (-not $Check) {
    New-Item -ItemType Directory -Force (Split-Path $StatePath) | Out-Null
    $state = [ordered]@{
        SetupVersion   = [int]$Config.SetupVersion
        CompletedAtUtc = (Get-Date).ToUniversalTime().ToString('o')
        UnityVersion   = $unityVersion
    }
    $json = $state | ConvertTo-Json
    [System.IO.File]::WriteAllText($StatePath, $json, (New-Object System.Text.UTF8Encoding($false)))
}
Write-Host 'セットアップは完了しています。Unity Hub からプロジェクトを開いてください。' -ForegroundColor Green
exit 0
