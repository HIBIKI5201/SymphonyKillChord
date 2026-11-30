---
name: skc-session-spec-sync
description: "セッション終了時にgit差分と設計判断から更新すべきNotion仕様書・モジュール文書を特定し、pull・編集・dry-run差分提示・承認後の反映まで進める。必要に応じDocs/agent/handoffsやフォーラム・Issueへ振り分ける。"
---

# Session Spec Sync

[AGENTS.md](../../../AGENTS.md) を優先する。セッション終了時に実装変更と設計判断を整理し、仕様書の正本（Notion）と記録先へ反映する入口スキルである。

1. **変更の収集**: `git status`・`git diff`・コミット差分から変更ファイルを特定し、コード実体（型名・`<summary>`・`Order`・依存）と設計判断を整理する。外部仕様やクラス構成に影響がない内部修正だけなら「仕様書更新不要」として終える。
2. **記録先の振り分け**: [トリアージと対応表](references/triage-and-mapping.md) に従い、Notion仕様書（システムリスト・仕様リスト・用語）と、引継ぎ（`Docs/agent/handoffs/`）・未確定相談（`skc-notion-entry`）・残課題（`skc-issue-report`）に分ける。
3. **対象特定と現行確認**: 必要なら `git submodule update --init --remote --depth 1 -- Docs/NotionSpecifications` で写しを更新し、最終更新日時を控える。`spec_search`（または `python KillChordConductor/Tools/notion/spec_query.py search`）で対象ページを引き、`get <page id>` で現行記述と突き合わせる。許可範囲外は手動編集リストへ回す。
4. **dry-run → 1段階承認 → 反映**: [skc-notion-spec-write](../skc-notion-spec-write/SKILL.md) で `pull`・最小差分編集・`push`（dry-run）まで進め、更新一覧・実差分・振り分け案をまとめて提示する。明示承認を得てから `--confirm` で送信する。
5. **報告と後処理**: [締めくくりチェックリスト](references/wrapup-checklist.md) に従い変更表・ミラー更新日時・手作業項目を報告する。作業途中の場合のみ `Docs/agent/handoffs/` と [Docs/agent/index.md](../../../Docs/agent/index.md) を更新する。

## 厳守事項
- `Docs/NotionSpecifications/` を直接編集しない。
- 承認なしに `--confirm` を付けない。
- 推測で書かずコード実体と照合する。正本規則はリンク先を参照する。
