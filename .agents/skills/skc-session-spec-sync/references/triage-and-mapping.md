# トリアージと対応表

セッション中の変更を「仕様の正本（Notion）」と「記録・相談・課題」へ正しく振り分ける基準。運用の正本は Notion「Notion プロジェクト ドキュメントの運用」（page id `3e37c2c6-cc02-815b-9dac-f6b834c1e56b`）である。

## 1. 変更種別と反映先

| 変更・判断の種類 | 反映先 | 手段・参照先 |
| --- | --- | --- |
| クラス増減・層構造・`Initializer.Order`・依存・処理フロー | Notion「システムリスト」（page id `27d7c2c6-cc02-81ee-963f-f0e4195b52e0`） | [skc-notion-spec-write](../../skc-notion-spec-write/SKILL.md) + [module-docs.md](../../skc-notion-spec-write/references/module-docs.md) |
| プレイヤーから見た挙動・ルール・UI・パラメータ仕様 | Notion「仕様リスト」（page id `27d7c2c6-cc02-8131-aee3-cf5d08b0b03a`）等 | [skc-notion-spec-write](../../skc-notion-spec-write/SKILL.md) + [writing-rules.md](../../skc-notion-spec-write/references/writing-rules.md) |
| 新規用語・概念名の追加や定義変更 | Notion「用語」（page id `27d7c2c6-cc02-813b-a93f-e6baf4d4f679`） | [skc-notion-spec-write](../../skc-notion-spec-write/SKILL.md) |
| 作業途中の状態・次セッションへの引継ぎ | `Docs/agent/handoffs/<YYYY-MM-DD>_<topic>.md`（+ [index.md](../../../../Docs/agent/index.md)） | [Docs/agent/README.md](../../../../Docs/agent/README.md) に従い作成 |
| 未確定の仕様相談・要検討事項 | Notion「仕様検討フォーラム」 | [skc-notion-entry](../../skc-notion-entry/SKILL.md) |
| 既知の不具合・スコープ外の残課題 | GitHub Issue（※モジュール文書に「既知の課題」節は作らない） | [skc-issue-report](../../skc-issue-report/SKILL.md) |

## 2. 仕様書更新不要と判断する基準

以下に該当する場合は「仕様書更新不要」と報告し、Notion への書き込みを行わない。

- 挙動・クラス構成・初期化順・依存関係が変わらない内部リファクタリングのみ
- コメント・フォーマット・テストコードのみの修正
- 実験的な未確定コードで、まだ仕様として採用されていない（この場合は引継ぎかフォーラムへ回す）

## 3. 対象ページの探索と書き込み可否の確認

1. まず MCP `spec` の `spec_search`（使えないときは `python KillChordConductor/Tools/notion/spec_query.py search <機能名・用語>`）で候補を絞る。
2. 該当ページを `spec_get`（または `python KillChordConductor/Tools/notion/spec_query.py get <page id>`）で読み、現行記述と今回の実装差分を比較する。
3. [SinfoniaOperator/sinfonia-operator.env.json](../../../../SinfoniaOperator/sinfonia-operator.env.json) の `NOTION_WRITE_ALLOWED_ROOTS` 配下にあるか確認する。
   - 許可範囲内: `NotionMarkdownWriter` で `pull` → 編集 → `push`（dry-run）へ進む。
   - 許可範囲外: 勝手に許可リストへ足さず、「手動編集が必要なページ」として更新案だけをユーザーへ提示する。
4. 参照したミラーの最終更新日時を `git -C Docs/NotionSpecifications log -1 --format=%cI` で取得して控える。
