# 開発運用・Ruleset 照合・個人メモリ仕分け・証跡出力区分レポート（2026-12-02）

対象 Issue: `#2362`（P9, P11）、`#2363`（P7, P9, P10, P12）

---

## 1. 二段階 PR 運用と GitHub Ruleset 照合（#2362 P11 / OPS-04, OPS-17）

### 1.1 二段階 PR の適用対象（2026-10-16 決定との照合）
`ValidatePRTarget.yml` と `AGENTS.md`（`.agents/skills/skc-feature-flow/references/branch-rules.md`）を照合し、意図どおり一致していることを確認した。

| ブランチ種別 | 許可されるマージ先 | 検証ワークフロー | 備考 |
| --- | --- | --- | --- |
| `feature/<段階>/<作業名>/<作業者>` | 同階層の `feature/<段階>/<作業名>/master` | `ValidatePRTarget.yml`（`pr-target`） | 二段階 PR の 1 段目 |
| `feature/<段階>/<作業名>/master` | `develop` | `ValidatePRTarget.yml` / `ValidateDevelopPR.yml` | `AutoCreateDevelopPullRequest.yml` が Draft 自動生成 |
| `hotfix/<作業対象>`・非 `feature/` | `develop` | `ValidatePRTarget.yml` / `ValidateHotfixPR.yml` | 小規模・緊急修正の直接経路 |
| `develop` | `main` または `feature/**/master`（同期） | `ValidatePRTarget.yml` | 公開系列限定 |

### 1.2 Ruleset 実設定との照合結果
- **`master-review`（id: `10234589`, 対象: `refs/heads/feature/**/master`）**:
  - 従来 `non_fast_forward` と `required_status_checks`（`pr-target`）のみで、`pull_request` ルールが未設定だった（OPS-04）。
  - 2026-12-02 に実 Ruleset へ `pull_request` ルール（`required_approving_review_count: 0`, `allowed_merge_methods: ["merge"]`）を追加し、`.github/rulesets/master-review.json` を実設定と同期した。これにより、作業者のセルフマージは可能にしたまま、`feature/**/master` への直接 push を禁止できる。
- **`protect-develop`（id: `10139002`, 対象: `refs/heads/develop`）**:
  - `deletion`, `non_fast_forward`, `creation`, `pull_request`（承認 1 名・最新 push 承認・`merge` のみ）, `required_status_checks`（`develop-pr-rule`, `pr-target`）の 5 ルールが有効であり、`.github/rulesets/protect-develop.json` と完全一致。
  - **残課題（#2361 P3 / #2362 P9）**: Unity ライセンス Secrets（`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`）を登録し、`ValidateUnityEditMode.yml`（ステータス `unity-editmode`）の初回成功を確認した後、`protect-develop` の必須チェックへ `unity-editmode` を追加する（`.github/rulesets/README.md` に従い変更後に JSON も更新する）。

---

## 2. 個人メモリの仕分け（#2363 P7 / H09）

Claude Code プロジェクトメモリ索引の 29 項目を「既に共有済み / 今回リポジトリへ昇格・確認 / 個人環境・一時メモとして保持」に分類した（秘密情報・ローカル絶対パス・外部識別子は含めない）。

| 記憶項目 | 区分 | 根拠・反映先 |
| --- | --- | --- |
| PR は必ずテンプレを使う | 既に共有済み | `AGENTS.md`、`.github/PULL_REQUEST_TEMPLATE.md`、`skc-feature-flow/references/pull-requests.md` |
| ブランチ運用と PR の 2 段階フロー | 既に共有済み | `AGENTS.md`、`skc-feature-flow/references/branch-rules.md` |
| Issue クローズは Stage2 PR のみ | 既に共有済み | `.github/PULL_REQUEST_TEMPLATE.md`、`skc-feature-flow/references/branch-and-implementation.md` |
| ブランチは作業前に空 push | 既に共有済み | `AGENTS.md`、`skc-feature-flow/references/branch-and-implementation.md` |
| PR 状態確認後に追加 push | 今回確認・明文化 | `skc-feature-flow/SKILL.md` および `references/branch-and-implementation.md` に待機・状態確認手順として明記（#2363 P12 兼ねる） |
| DataID 形式の識別子優先 | 既に共有済み | `skc-planner-masterdata-workflow`、`CodeGuidelines.md`、EditMode `DataIDIntegrityChecker` |
| worktree・クローン禁止（本クローン使用） | 個人/運用規約として確認 | 手元のストレージ容量制約（2026-11-16 決定）。CI や他メンバー環境では強制しないため個人/運用ルールとして保持 |
| `unity open` は位置引数で渡す | 既に共有済み | `skc-ai-debug-attack-queue/SKILL.md:12`、`AGENTS.md` |
| Python 一括置換は改行保持（`rb`/`wb`, `newline=""`） | 既に共有済み | `skc-feature-flow/references/branch-and-implementation.md:34` |
| SinfoniaOperator 構成・Notion Exporter 停止要因・Watchdog | ツール仕様として共有済み | `SinfoniaOperator/` README・コード・`skc-sinfonia-importers` |
| ZString と NuGet Unsafe DLL 依存・AssetStoreTools サブモジュール | CI・手順書で共有済み | `BuildAndRelease.yml`、`ValidateUnityEditMode.yml`、`KillChordUnity/BuildRunner/README.md` |
| Unity なしでの `dotnet build` 代替コンパイル限界 | 運用判断として保持 | 正式なコンパイル確認は `unity recompile` を正本とし、代替手段は個人環境メモに留める |
| Unity シーン保存の YAML 並べ替え注意・PlayMode 手順 | 既に共有済み | `skc-ai-debug-qa` / `skc-ai-debug-attack-queue`、検証契約 |
| ランナー起動・ジャンクション問題 | 個人/ランナー環境固有 | `KillChordUnity/BuildRunner/README.md` に記載済み（ジャンクションは別対応） |
| `python3` スタブ・Codex CLI パス | 個人 Windows 環境固有 | 個人環境依存（Codex 委任は廃止済み） |
| NavMesh Editor API フリーズ注意・Drive 所有者制約 | 注意メモとして保持 | 個別作業時の前提（Drive ID 等は公開文書へ転載しない） |
| Notion 不変/可変ページ・移行記録・資産 DB 改名・フォーラム変更履歴 | 既に共有済み | `Docs/agent/README.md`、`skc-notion-spec-write`、`skc-session-spec-sync` |
| 過去セッション状態（`#2059` 素材待ち・ディレクター判断 21 件・`autonomous-develop-merge-allowed`・`TGS/G-Lab`） | 個人/履歴メモとして保持 | 恒久規則へ昇格せず、関連 Issue・`Docs/agent/reports/` を正本とする |

---

## 3. 一時出力・共有出力の区分と QA 証跡メタデータ（#2363 P9, P10 / H13, H14, H17）

### 3.1 出力先の寿命と公開可否（P10）
| 分類 | 置き場 | Git 管理 | 寿命・用途 |
| --- | --- | --- | --- |
| Unity 一時ディレクトリ | `KillChordUnity/Temp/` | 除外（Unity 管理） | 作業原稿・PR 本文・引継ぎ資料を**置かない**（Unity 終了時に消失するため） |
| QA 生証跡 | `.ai-debug-qa/runs/<runId>/`・`.uloop/` | 除外（再生成可） | ローカル計測・JSONL 生ログ。必要な要約だけを報告に転記 |
| 単発調査・監査レポート | `Docs/agent/reports/<YYYY-MM-DD>_<topic>.md` | 追跡対象 | 秘密・Drive ID・個人絶対パスを除去したうえでコミット |
| 引継ぎ・作業計画 | `Docs/agent/handoffs/<YYYY-MM-DD>_<topic>.md` | 追跡対象 | 目的・ブランチ/PR・検証結果・残課題のみ記録 |
| ツール一括解析出力 | `Docs/agent/analysis/<tool>/<YYYY-MM-DD>_<target>/` | 追跡対象 | 同上 |

### 3.2 QA 証跡のメタデータ連結（P9）
- `.agents/skills/skc-ai-debug-attack-queue/scripts/qa-aging.mjs` の `summary.json` に `gitSha`・`isDirty`・`specRevision`・`scene`・`evidenceKind: "assisted-editor"` を自動記録するよう拡張した（ローカル絶対パスは含めない）。
- `qaVerdict` は引き続き `Unverified` とし、Editor 補助観測と実機合否を区別したうえで PR「確認済みの内容」欄へ転記する。

---

## 4. P12（PR 自動化とエージェント待機の整理）
- 2026-11-08 の Codex 委任廃止（`#2755`, `#2756`）により `#2363` P8（Codex 資源予約）は前提が消滅し、P11（ハーネス回帰テストの CI 化）は `AgentHarness.yml` で稼働済みである。
- P12（PR 自動化と待機手順）は `.agents/skills/skc-feature-flow/references/branch-and-implementation.md` および `pull-requests.md` へ状態確認手順（`AutoCreateMasterBranch.yml` の `--branch` 特定待機、追加 push 前の PR `state` 照合、`AutoCreateDevelopPullRequest.yml` 完了待機）を明文化して完了とした。
