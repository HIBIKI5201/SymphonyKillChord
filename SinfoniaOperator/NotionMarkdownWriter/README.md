# Notion Markdown Writer

Notionのプロジェクト ドキュメントページへMarkdownで書き込むツールです。
`NotionMarkdownExporter`が読み取り専用なのに対して、こちらは作成と部分更新を担当します。

Notion API `2026-03-11` のMarkdown Content APIを使うため、ブロックJSONを組み立てる必要はありません。

## 安全のための制限

- **書き込めるのは許可ページとその配下だけ**です。`sinfonia-operator.env.json`の
  `NOTION_WRITE_ALLOWED_ROOTS`に列挙したページID自身か、その子孫以外は、送信前に拒否します。
- **更新は部分置換（`update_content`）だけ**です。全文置換（`replace_content`）と
  子ページ削除（`allow_deleting_content`）は実装していません。
- ページを消すときは`archive`でゴミ箱へ移します。完全削除はできず、Notion上で復元できます。
  書き込み許可ルート自身は対象外で、子ページがあるページは`--with-children`を付けないと止まります。
- `--confirm`を付けるまで**何も送信しません**。既定は差分表示のみです。
- pull以降にNotion側が更新されていた場合、`last_edited_time`の比較で中断します。
- APIが本文を分割して返す巨大ページは、原文が欠けた状態で差分を作らないよう編集を拒否します。
- 書き込み系リクエスト（POST・PATCH）はサーバーエラーで再試行しません。二重適用を避けるためです。

## 初期設定

1. Notionの内部インテグレーションに、コンテンツの**挿入・更新権限**を付与します
   （読み取りだけではページ作成・更新が403になります）。
2. 書き込みを許可するページのIDを`sinfonia-operator.env.json`へ列挙します。

```json
{
  "NOTION_WRITE_ALLOWED_ROOTS": [
    "27d7c2c6-cc02-818d-95ec-c1dc9a3c6761",
    "27d7c2c6-cc02-819a-9547-f211f355dfec"
  ]
}
```

`NOTION_TOKEN`は秘密設定`Secrets/secrets.json`（[Secrets/README.md](../../Secrets/README.md)）または環境変数から読み取ります。旧パス`KillChordUnity/UserSettings/KillChord/secrets.json`・`SinfoniaOperator/sinfonia-operator.secrets.json`も移行期間中は読み込みますが、読み込んだときは移行を促すログを出します。
この公開設定はGitで共有されるため、許可ページの追加はレビュー対象になります。

## 使い方

エクスポート済みのMarkdownはリンク変換や装飾マーカーの削除を経ており、Notionの原文とは一致しません。
そのため編集は、`pull`で取得した**原文**に対して行います。

```powershell
# 1. 編集の基準になる原文を取得する（ローカルの.mdパス、URL、IDのいずれでも指定できる）
./NotionMarkdownWriter.exe pull "Docs/NotionSpecifications/Symphony Kill Chord/システム概要/システムリスト/Bossシステム.md"

# 2. 表示された作業ファイルを普通に編集する

# 3. 差分を確認する（送信しない）
./NotionMarkdownWriter.exe push "SinfoniaOperator/.notion-work/xxxxxxxx-Bossシステム.md"

# 4. 送信する
./NotionMarkdownWriter.exe push "SinfoniaOperator/.notion-work/xxxxxxxx-Bossシステム.md" --confirm
```

子ページの作成:

```powershell
./NotionMarkdownWriter.exe create draft.md --parent "Docs/NotionSpecifications/Symphony Kill Chord/システム概要.md" --confirm
```

本文の最初の行は`# ページ名`にしてください。この見出しがページタイトルになり、本文からは取り除かれます。

データベースへ行を追加するときは、`--set`でタイトルを含むプロパティを指定します。
`select`・`status`・`multi_select`などは、選択肢の名前を完全一致で書きます。
本文の先頭の見出しが`--set`のタイトルと同じ場合は、本文から取り除かれます。違う見出しは本文として残ります。
`people`（担当者など）は、カンマ区切りのNotionの表示名かユーザーIDで書きます。名前は空白の有無を無視して照合し、
インテグレーションから見えるユーザー（`GET /users`）の中から探します。

タスク・議事録・仕様検討フォーラムの行は、JSONから`KillChordConductor/Tools/notion/apply_entry.py`で作れます（`.claude/skills/skc-notion-entry`）。

```powershell
./NotionMarkdownWriter.exe create row.md --parent "<データベースのURL|ID>" --set "名前=ページ名" --set "ステータス=検討中" --confirm
```

ページをゴミ箱へ移す（確認だけなら`--confirm`を付けない）:

```powershell
./NotionMarkdownWriter.exe archive "<Markdownパス|URL|ID>" --confirm
```

データベースの実体を別ページの直下へ移す（確認だけなら`--confirm`を付けない）:

```powershell
./NotionMarkdownWriter.exe move-database "<データベースの_database.mdパス|URL|ID>" --to "<移動先ページのMarkdownパス|URL|ID>" --confirm
```

データベースID・行・ビュー・リレーションは変わりません。移動元と移動先の両方が許可ページの配下にある必要があります。
リンクドビューはデータソースを持たないため対象外です。元の位置へのリンクドビュー作成と、移動先ページ内での並べ替えはNotion上で行います。

### macOS / Linuxで実行する

配布用の`NotionMarkdownWriter.exe`はWindows専用です。それ以外のOSでは、.NET 10 SDKを入れたうえで
`run-tool.sh`から実行します。ソースから`dotnet run`でビルドして起動し、引数はexeと同じです。
Windowsで実行した場合は、Git Bashなどからでもexeをそのまま起動します。

```bash
./SinfoniaOperator/run-tool.sh NotionMarkdownWriter pull "<Markdownパス|URL|ID>"
```

## 作業ファイル

`pull`は作業ファイルと、同じ場所に`<ファイル名>.notion-pull.json`（pull時点の原文・ページID・最終更新日時）を出力します。
既定の出力先は`SinfoniaOperator/.notion-work/`で、Gitの除外対象です。
`push`の成功後は反映後の本文で作業ファイルとサイドカーを上書きし、送信内容どおりに反映されたかを確認します。

## 差分の作り方

`push`は作業ファイルとpull時点の原文を行単位で比較し、変更区間を`old_str`/`new_str`へ変換します。
`old_str`はページ内で一意でなければならないため、一意になるまで前後の行を文脈として自動的に足します。
繰り返しの多い文面などで一意にできない場合は、送信せずエラーになります。

## ローカルミラーとの関係

`push`はNotionを更新しますが、`Docs/NotionSpecifications/`のエクスポート結果は更新しません。
ミラーを最新化するには`NotionMarkdownExporter`を実行してください（全ページの再取得になります）。

## ブロックIDで直接編集する

`push`はMarkdown全文の文字列一致（`old_str`/`new_str`）で動くため、巨大な画像ブロックに挟まれた短文や、
同名のトグルの見出しなど、**周囲の文脈だけで一意に特定できない箇所は安全に編集できません**。
その場合はブロックID（Notion上で対象を右クリック→「リンクをコピー」した末尾の`#<block-id>`）を直接指定します。

```powershell
# 既存ブロックのリッチテキストを書き換える（段落・見出し・トグル・リスト項目など）
./NotionMarkdownWriter.exe edit-block "https://www.notion.so/xxx#3437c2c6cc028025a43ed3f019c3806e" --text "イメージ図（旧案：円形）" --confirm

# 親（ページ・トグルなど）の子要素の末尾に段落を1件追加する
./NotionMarkdownWriter.exe append "<親のURL|ID>" --text "本文 <mention-page url=\"...\">表示名</mention-page>" --confirm

# 指定したブロックの直後に段落を1件追加する
./NotionMarkdownWriter.exe append "<親のURL|ID>" --after "<直前のブロックのURL|ID>" --text "本文" --confirm
```

`edit-block`はリッチテキストの全体を置き換えます。`--text`には`<mention-page url="...">表示名</mention-page>`で
ページメンションを書けます。変更前のブロックにメンション・リンク・装飾（太字・色など）があると、それらが消えるため
止まります。消えてよい場合だけ`--discard-formatting`を付けてください。

`append`の`--after`は、Notion-Version 2026-03-11の`position`（`{"type": "after_block", "after_block": {"id": "<block-id>"}}`）
で送ります。このバージョンでは旧来の`after`パラメータは拒否されます（2022-06-28では`after`が使えます）。
`/blocks/{id}/move`のような**既存ブロックの並び替え**エンドポイントはありません。

## 実装メモ

- `NotionIdentifier`・`RequestRateLimiter`・`NotionApiException`は`NotionMarkdownExporter`とソースを共有しています（csprojのリンク参照）。
- 設定ファイルとリポジトリルートの探索は、エクスポーターの`ExporterOptions`と同じ規則を`WriterEnvironment`へ実装しています。
- ページの移動（`move`）は`PATCH /pages/{id}`ではなく`POST /pages/{id}/move`でしか効かない（前者は200を返すが親を変更しない）。
  `MoveCommand`は送信後に親を再取得し、実際に変わったか検証してから成功と報告する。
- データベースの移動（`move-database`）は`PATCH /databases/{id}`の`parent`で送る。`MoveDatabaseCommand`は
  応答の親が移動先ページになったかを検証してから成功と報告する。
- `edit-block`・`append`は`GET/PATCH /blocks/{id}`・`PATCH /blocks/{id}/children`（classic Blocks API）を使う。
  Markdown Content API（`update_content`）と併用できる。
