# 締めくくりチェックリスト

## 1. 編集・dry-run 前の確認

- [ ] `Docs/NotionSpecifications/` 配下を直接編集していない（必ず `NotionMarkdownWriter pull` の作業ファイルを編集する）
- [ ] コミットメッセージからの推測ではなく、変更されたコード実体（型名・`<summary>`・`Order`・依存）と照合した
- [ ] 変更に関係する節だけを最小差分で編集し、無関係な既存節を書き換えていない
- [ ] [writing-rules.md](../../skc-notion-spec-write/references/writing-rules.md)（である調・句点・見出し規則）に従っている
- [ ] モジュール文書を更新する場合、[module-docs.md](../../skc-notion-spec-write/references/module-docs.md)（クラス一覧のトグル見出し・処理フローの子ページ化・「既知の課題」節を作らない）に従っている

## 2. 1段階承認の提示内容

`pull` → 編集 → `push`（dry-run）まで終えたら、以下を1回にまとめてユーザーへ提示し、送信の承認を取る。

1. **Notion 更新対象の一覧**: ページ名・操作（更新/新規作成）・変更の要点
2. **dry-run の実差分**: `NotionMarkdownWriter push` の出力要点
3. **手動編集が必要なページ**: 書き込み許可範囲外・API上限などで自動反映できないもの
4. **仕様書以外の振り分け案**: 引継ぎ資料（`Docs/agent/handoffs/`）・フォーラム（`skc-notion-entry`）・Issue（`skc-issue-report`）の有無

ユーザーの明示承認を得てから `push --confirm`（および承認された `apply_entry.py --confirm` / 引継ぎ作成）を実行する。

## 3. 完了報告（必須）

1件でも Notion へ書き込んだら、[skc-notion-spec-write](../../skc-notion-spec-write/SKILL.md) の「報告する（必須）」の表（操作 / ページ / 配置 / 内容 / 状態）で報告し、以下を添える。

- 参照したページと仕様書ミラーの最終更新日時（`git -C Docs/NotionSpecifications log -1 --format=%cI`）
- 反映できなかった項目と原因
- 人が手作業で直す必要がある項目

## 4. 作業途中の引継ぎ資料（必要な場合のみ）

作業が未完了のままセッションを終える場合のみ、`Docs/agent/handoffs/<YYYY-MM-DD>_<topic>.md` を作成し、[Docs/agent/index.md](../../../../Docs/agent/index.md) に1行追加する。

- 残す内容（[Docs/agent/README.md](../../../../Docs/agent/README.md) 準拠）: 目的、現在のブランチ・PR、変更したパス、検証結果、未解決点、次の操作のみ
- 置かないもの: 会話ログ全文、仕様書全文の転載、秘密情報（トークン・DriveのIDやリンク・メールアドレス等）
