# Secrets（秘密情報の置き場）

API キー・トークン・パスワードなどの秘密情報は、すべてこのフォルダの `secrets.json` 1つにまとめる。
Unity のエディタツール・SinfoniaOperator の各 CLI・KillChord Conductor とそのツールが、同じファイルを読む。

- `secrets.json` は Git の管理外（ルートの `.gitignore`）。このフォルダで Git が管理するのは、この README と `secrets.example.json` だけ。
- 値は1つの JSON オブジェクトに、キーをアッパースネークケースで並べる。使わないキーは空文字のままでよい。
- GitHub Actions が使う秘密情報（Steam のアップロード、CI の Android 署名など）は、これまでどおりリポジトリの Secrets に置く。このファイルとは別物。

## はじめて使うとき

1. 管理者から `secrets.json` を受け取って、このフォルダに置く。
2. 受け取れないときは、`secrets.example.json` を `secrets.json` という名前でコピーし、自分の作業に要るキーだけ埋める。

`.\conductor.exe status` で、ファイルがあるかと、空のキーを確認できる（値は表示しない）。

## ほかの人に渡すとき

- `secrets.json` をそのまま渡す。相手はこのフォルダに置くだけで使える。
- 渡すのは、本人だけが見られる場所（Discord の DM、本人だけに共有した Google Drive のファイルなど）にする。チャンネル・Issue・PR・コミットには貼らない。
- 相手の役職で使わないキーは、空にしてから渡してよい。
- 漏れたかもしれないときは、そのキーを発行元で無効にして作り直し、全員の `secrets.json` を差し替える。

## キーの一覧

| キー | 使うもの | 中身 |
| --- | --- | --- |
| `NOTION_TOKEN` | SinfoniaOperator（NotionMarkdownExporter・NotionMarkdownWriter・Bot）、Unity の SinfoniaOperator ウィンドウ、`KillChordConductor/Tools/notion/apply_entry.py` | Notion インテグレーションのトークン |
| `DISCORD_BOT_TOKEN` | SinfoniaOperator（Bot・DiscordLogExporter）、Unity の SinfoniaOperator ウィンドウ | Discord Bot のトークン |
| `DISCORD_WEBHOOK_URL` | SinfoniaOperator の通知 | Bot の代わりに使う Discord の Webhook URL（任意） |
| `GITHUB_TOKEN` | SinfoniaOperator のブランチ調査 | GitHub のアクセストークン（任意。無いと匿名アクセスになる） |
| `GEMINI_API_KEY` | SinfoniaOperator の仕様検索の要約 | Gemini の API キー（任意。無いと要約しない） |
| `GOOGLE_SERVICE_ACCOUNT_JSON_KEY` | Unity の Drive Import（素材の取り込み・アップロード） | Google のサービスアカウントの JSON 鍵。文字列でも JSON オブジェクトのままでもよい |
| `GOOGLE_API_KEY` | Unity の CSV Importer・訳語の正本との同期 | 公開された Google Drive のファイルを読む API キー |
| `TICKET_SYSTEM_API_KEY` | Unity のチケットシステム | チケットシステム（GAS）の API キー |
| `SKC_ANDROID_KEYSTORE_PATH` | Unity の AutoBuilder（手元の Android ビルド） | アップロード鍵（`.jks` / `.keystore`）の絶対パス |
| `SKC_ANDROID_KEYSTORE_PASS` | 同上 | 鍵ファイルのパスワード |
| `SKC_ANDROID_KEYALIAS_NAME` | 同上 | 鍵の別名 |
| `SKC_ANDROID_KEYALIAS_PASS` | 同上 | 鍵の別名のパスワード |

- Android 署名の4つは、同じ名前の環境変数があればそちらを使う（CI はリポジトリの Secrets から環境変数で渡す）。
- SinfoniaOperator のキーは、ファイルに無ければ同じ名前の環境変数から読む。
- Unity の Project Settings（Drive Import・TicketSystem）や各ウィンドウの API キー欄で入力した値も、このファイルに保存される。

## 前の置き場所から移す

以前は秘密情報が次の場所に分かれていた。

| 前の場所 | 移し方 |
| --- | --- |
| `KillChordUnity/UserSettings/KillChord/secrets.json` | Unity を閉じて `Setup.bat`（mac は `Setup.command`）を実行すると、ここへ移す |
| `SinfoniaOperator/sinfonia-operator.secrets.json` | 同上（上のファイルが無いときだけ移す） |
| Unity の EditorPrefs（CSV Importer・訳語の同期の API キー） | そのウィンドウを開くと自動で `GOOGLE_API_KEY` へ移す |
| Project Settings > KillChord > Drive Import・TicketSystem | 「共通ファイルへ移す」を押す |

移すまでの間は、各ツールが前の場所も読み、移すよう警告を出す。
