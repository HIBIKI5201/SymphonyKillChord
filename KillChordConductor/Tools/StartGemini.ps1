# スクリプトの2つ上のディレクトリ（リポジトリのルート。スクリプトは KillChordConductor/Tools にある）
$targetDir = Join-Path $PSScriptRoot "../.."

# フルパス化
$targetDir = Resolve-Path $targetDir

# ディレクトリ移動
Set-Location $targetDir

# gemini コマンド実行
gemini