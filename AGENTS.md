# 作業の入口
> 正本はNotion(PD)「GitHub 運用規定」。本ファイルは写し。差分時はPD優先。
- ユーザー指示を優先。既存変更を保持し対象パスだけstageする。
- 対象・完了条件・検証を先に決め、資料は [README](Docs/agent/README.md#必要な資料だけを読む) で選ぶ。
- 探索は `rg --files -g` / `rg -n` で絞る。全体列挙や全文読込を避ける。

# コーディング規則と仕様
- C#変更・レビュー時: [設計思想](KillChordUnity/Assets/Scripts/DesignPhilosophy.md)、[コード規約](KillChordUnity/Assets/Scripts/CodeGuidelines.md)、対象レイヤーのクラス責務を読む。
- 機能仕様は `Docs/NotionSpecifications` の対象のみ読む。`Docs/NotionMigration` は根拠にしない。

# エージェントの出力
- 解析・監査・調査・引継ぎは `Docs/agent/` に置いてコミットする。構成は [README](Docs/agent/README.md) に従い、構成外フォルダは作らない。

# 作業の許可範囲
- 実装・修正は明示依頼時のみ行う（CG-002）。レビュー・調査のみではコードを変えず `Docs/agent/` に出す。
- 出力先・Git・Unity・外部送信の制限は独立条件として守り、委任時もそのまま渡す。

# Unity検証の前に
- CLI（`--project-path KillChordUnity`）を使う。`unity open`→`unity status --until-ready`、`unity recompile`。ダイアログは`skc-unity-dialogs`。
- recompile・テスト・Play前に `node KillChordConductor/Tools/harness/unity-preflight.mjs` を実行する（hook対応環境は自動）。未保存やPlay中なら止まりユーザー確認。自分のPlayは止めてよい。

# ブランチ・PR
- 作業は指定ブランチ（無ければ `feature/[段階]/[作業名]/agent`）。新規は編集前に空pushし同階層master生成を確認する。
- master直編集禁止。feature作業→同階層masterへPR・セルフマージし、master→developのDraft PRを確認。feature以外のPR先はdevelop。
- 詳細は [運用規則](.agents/skills/skc-feature-flow/references/branch-rules.md)、feature-flow時は [共通スキル](.agents/skills/skc-feature-flow/SKILL.md)。
- PRは `.github/PULL_REQUEST_TEMPLATE.md` に従う。テスト実行・developマージ可否はユーザー指示に従う。
