# 秘密情報を Secrets/secrets.json 1つにまとめる（2026-12-11）

依頼: すべての秘密情報を1つの JSON にまとめ、ほかの人へ渡しやすくする。ルートに `Secrets/` を作って `secrets.json` を置き、Git の管理外にする。Unity・各モジュール・Conductor がこれを読む。

## 変更前の置き場所（棚卸し）

| 秘密情報 | 変更前の置き場所 | 読むもの |
| --- | --- | --- |
| `NOTION_TOKEN`・`DISCORD_BOT_TOKEN` など SinfoniaOperator のキー（`GEMINI_API_KEY`・`GITHUB_TOKEN`・`DISCORD_WEBHOOK_URL` を含む） | `KillChordUnity/UserSettings/KillChord/secrets.json`（さらに前は `SinfoniaOperator/sinfonia-operator.secrets.json`）。無ければ環境変数 | SinfoniaOperator の各 CLI（`OperatorConfig.FindSecretsConfigFile`）、Unity の SinfoniaOperator ウィンドウ、`KillChordConductor/Tools/notion/apply_entry.py` |
| `GOOGLE_SERVICE_ACCOUNT_JSON_KEY` | 同じ `secrets.json`（移行前は `DriveImportSecrets`） | Unity の Drive Import |
| `TICKET_SYSTEM_API_KEY` | 同じ `secrets.json`（移行前は `TicketSystemSettings.ApiKey`） | Unity のチケットシステム |
| Google の API キー（公開ファイルの読み取り） | Unity の EditorPrefs `KillChord.CsvImporter.ApiKey` | CSV Importer・訳語の正本との同期 |
| Android のアップロード鍵（場所・パスワード・別名） | 環境変数 `SKC_ANDROID_*` だけ | AutoBuilder（`AndroidReleaseSigning`） |
| Steam・Android 署名・Unity ライセンスなど CI 用 | GitHub の Secrets | GitHub Actions（今回は変えない） |
| ランナー登録トークン | その場で発行して渡すだけ（保存しない） | `BuildRunner/setup-runner.ps1`（対象外） |

KillChord Conductor（C++）は秘密情報を使っていなかった。`KillChordUnity/Assets/DevelopProducts/TicketSystem` は試作の別コピーで、本体（`Assets/Editor/Scripts/TicketSystem`）とは別の設定を持つ。今回は触っていない。

## 変更後

- 正本は `Secrets/secrets.json`（Git の管理外）。ひな形 `Secrets/secrets.example.json` と説明 `Secrets/README.md` だけを管理する。`SinfoniaOperator/secrets.sample.json` はひな形へ統合して消した。
- SinfoniaOperator: `OperatorConfig.FindSecretsConfigFile` が祖先から `Secrets/secrets.json` を探し、無ければ前の2つの場所を警告付きで読む。
- Unity: `SharedSecrets` が `Secrets/secrets.json` を読み書きする。無ければ前の場所を警告付きで読み、書き込むときに新しい場所へ移して前のファイルを消す（読めないファイルは消さない）。CSV Importer・訳語の同期の API キーは `GOOGLE_API_KEY` に移し、EditorPrefs の値は開いたときに自動で移す。Android 署名は環境変数を優先し、無ければ同じ名前のキーを読む。SinfoniaOperator ウィンドウの既定パスも変えた。
- Conductor: `conductor status`（GUI の「気をつけること」）が、ファイルの有無・JSON として読めるか・空のキーの名前を出す。値は出さない。
- Setup.bat / Setup.command（SetupVersion 5）: 前の場所のファイルを `Secrets/secrets.json` へ移す。無ければ受け取り方を案内する（Info）。

## 残り

- 配布用の exe（`SinfoniaOperator/*.exe`、ルートの `conductor.exe`・`KillChordConductor.exe`）と Unity 用の `SinfoniaOperator.Core.dll` は、このクラウド環境から .NET SDK・ビルド成果物を取れないため作り直していない。PC で作り直すまで、古い exe は新しい場所を読まない（前の場所なら読む）。
