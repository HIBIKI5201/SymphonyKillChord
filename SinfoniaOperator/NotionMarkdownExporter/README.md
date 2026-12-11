# Notion Markdown Exporter

Notionのルートページ以下をEnhanced Markdown APIで再帰取得するWindows向けツールです。
子ページ、データベース行、画像、添付ファイルをローカルへ保存し、子ページ参照を相対リンクへ変換します。
ページ名の無いメンション（`<mention-page url="..."/>`）には、書き出したページ・データベースのタイトルを補います（`<mention-page url="...">タイトル</mention-page>`）。書き出し範囲の外のページは元のまま残します。
ブロック背景色の装飾マーカー（例: `**{color="gray\_bg"}**` や見出し末尾の `{color="gray_bg"}`）は出力時に削除します。

## 初期設定

1. Notionで内部インテグレーションを作成し、コンテンツの読み取り権限を有効にします。
2. ルートページの`•••`メニューから`接続`を開き、作成したインテグレーションを追加します。
3. 公開設定`SinfoniaOperator/sinfonia-operator.env.json`の`NOTION_EXPORT_ROOT_PAGE`と、必要に応じて`NOTION_EXPORT_OUTPUT`を設定します。
4. リポジトリルートの`Secrets/secrets.json`（管理者から受け取るか、`Secrets/secrets.example.json`をコピーして作成）に`NOTION_TOKEN`と`DISCORD_BOT_TOKEN`を設定します。

```json
{
  "NOTION_EXPORT_ROOT_PAGE": "https://www.notion.so/ルートページのURL",
  "NOTION_EXPORT_OUTPUT": "Docs/NotionSpecifications"
}
```

`sinfonia-operator.env.json`はGitで共有する設定です。トークンは記載しないでください。
`Secrets/secrets.json`はGitの除外対象です。Notion・Discordのトークンはこのファイルだけに保存します。
このファイルはUnityのエディタツール・KillChord Conductorなど、リポジトリのすべてのツールの秘密設定と共用します（[Secrets/README.md](../../Secrets/README.md)）。
旧パス`KillChordUnity/UserSettings/KillChord/secrets.json`・`SinfoniaOperator/sinfonia-operator.secrets.json`も移行期間中は読み込みますが、読み込んだときは移行を促すログを出します。

## 実行

設定ファイルを用意した場合は、`SinfoniaOperator/NotionMarkdownExporter.exe`を実行します。
公開設定、秘密設定の順に自動で読み込みます。
`NOTION_TOKEN`は秘密設定ファイルまたは環境変数からのみ読み取ります。未設定の場合はエラーとして終了します。
ルートページと出力先が不足している場合は対話入力できます。

コマンドラインから明示的に指定する例:

```powershell
./NotionMarkdownExporter.exe `
  --root "https://www.notion.so/your-root-page-id" `
  --output "../Docs/NotionSpecifications"
```

画像や添付ファイルを取得しない場合:

```powershell
./NotionMarkdownExporter.exe --root "PAGE_ID" --no-assets
```

### macOS / Linuxで実行する

配布用の`NotionMarkdownExporter.exe`はWindows専用です。それ以外のOSでは、.NET 10 SDKを入れたうえで
`run-tool.sh`から実行します。ソースから`dotnet run`でビルドして起動し、引数はexeと同じです。
Windowsで実行した場合は、Git Bashなどからでもexeをそのまま起動します。

```bash
./SinfoniaOperator/run-tool.sh NotionMarkdownExporter --output "Docs/NotionSpecifications"
```

## メモリ使用量

取得したページ本文は、ページ単位でOSの一時ディレクトリへ直ちに退避します。
全ページの本文をRAMへ保持せず、リンク先の確定後に1ページずつ読み戻して出力します。
データベース行も25件ずつ逐次処理し、一時ファイルは正常終了時とエラー終了時のどちらでも削除します。

## 出力の更新

出力先の`.notion-export-manifest.json`には、このツールが生成したファイルだけが記録されます。
再実行時はNotionページの最終更新日時を前回のエクスポート完了日時と比較し、更新されたページと新規ページだけを再取得します。
更新されていないページのMarkdownと添付ファイルはそのまま保持し、Notion側で参照から外れたページや古い添付ファイルだけを削除します。
旧形式のマニフェストを使用している場合は、一度だけ全ページを再取得して差分更新用の情報を記録します。
出力先に手動で追加したファイルは削除しません。
マニフェストが破損している場合は、古いデータと新しいデータの混在を防ぐためエクスポートを停止します。
