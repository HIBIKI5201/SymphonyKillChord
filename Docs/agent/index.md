# Docs/agent の収録一覧

[README](README.md) の構成に沿って置いた主な成果物と、旧置き場から移したものの一覧。調査・引継ぎで既存の資料を探すときだけ読む。

## 収録済み

| パス | 内容 |
| --- | --- |
| `analysis/omnipotens/2026-07-18_symphony-kill-chord/` | Omnipotens 最終解析（アーキテクチャレビュー・仕様起点ドメインモデル・UX レビュー）。旧 `Docs/G-Lab/` |
| `analysis/anatomia-augur/2026-09-06_symphony-kill-chord/` | Anatomia / Augur の解析結果とドメイン突き合わせ・QA テストケース。旧 `spec/analysis/2026-09-06/`（Issue #2081） |
| `analysis/runtime-audit/2026-09-17_runtime-scripts/` | ランタイムコード監査（購読解除漏れ・GC・設計原則など 18 観点）。旧 `Docs/RuntimeAudit/`（Issue #2081） |
| `reports/2026-09-28_event-exhibition-meeting.md` | 今後のイベント出展・コンテスト応募の検討会議の議事録（候補の規約調査と決定） |
| `reports/2026-09-29_homepage-news-meeting.md` | ホームページのお知らせ追加（TGS出展・ファミ通掲載）の議事録（Issue #2321 / #2322、タスク） |
| `reports/2026-09-24_spec-implementation-diff.md` | Notion仕様書と `Assets/Scripts/Runtime` 実装の全体差分レポート（10ドメイン・実質18件、根拠の file:line つき） |
| `handoffs/2026-10-05_spec-implementation-diff-notion-update.md` | 上記差分を受けた Notion 仕様書更新の引継ぎ（16ページ分の追記・修正内容と再開手順） |
| `handoffs/2026-10-05_notion-spec-overview-cleanup.md` | Notion「仕様概要（仕様リスト）」の整理の引継ぎ（設定画面のパイロットで決めた書き方と残りの作業） |
| `handoffs/2026-10-05_spec-guide-reinforcement.md` | Notion「仕様書 ガイド」全ページの補強兼要約の引継ぎ（決定事項・作成済みの貼り付け用本文・残りの作業） |
| `handoffs/2026-10-21_store-release-preparation.md` | Google Play・Steam のストア公開準備の引継ぎ（申告・仕様書・素材・アップロード鍵の状況、10/31 に出せるストアページ、クローズドテストまでの手順、道具の注意点） |
| `handoffs/2026-11-28_steam-build-upload.md` | Steam 版のビルドを CI でアップロードしてビルド審査に出す手順（アカウント・config.vdf・Secrets・起動オプション・5分プレイ・予告編）と 11/28 時点の設定状況 |
| `reports/2026-10-01_design-review-summary.md` | 全体設計レビューの総括（10 観点の評価・観点をまたぐ問題・優先順位・限界。Issue #2358〜#2363・#2415〜#2418） |
| `reports/2026-10-01_design-review-google-drive.md` | 全体設計レビュー: Google Drive の構成・命名・所有権・共有権限・ID 依存（Issue #2358） |
| `reports/2026-10-01_design-review-notion-spec.md` | 全体設計レビュー: Notion 仕様書の情報設計・規則の競合・仕様とコードの差（Issue #2359） |
| `reports/2026-10-01_design-review-game.md` | 全体設計レビュー: コアループ・メタループ・チュートリアル・スコープ（Issue #2360） |
| `reports/2026-10-01_design-review-code.md` | 全体設計レビュー: コード・アーキテクチャ（設計思想への準拠・モジュール境界・テスト）（Issue #2361） |
| `reports/2026-10-01_design-review-ops.md` | 全体設計レビュー: ブランチ・PR・CI・ドキュメント・引継ぎの運用（Issue #2362） |
| `reports/2026-10-01_design-review-harness.md` | 全体設計レビュー: AI エージェントの運用基盤（指示・スキル・道具・検証・記憶）（Issue #2363） |
| `reports/2026-10-01_design-review-asset-pipeline.md` | 全体設計レビュー: Drive → Assets → Addressables のアセットパイプラインと命名（Issue #2415） |
| `reports/2026-10-14_director-decisions.md` | ディレクター判断 21 件の決定一覧（判定の正本・報酬・チュートリアル・用語・運用・公開条件・Drive） |
| `reports/2026-10-16_lead-programmer-decisions.md` | リードプログラマー判断の決定一覧（開発用処理の除外・DataID 検証・固定 ID・保存互換・モジュール境界・CI・Codex・rc タグ・性能） |
| `reports/2026-10-01_design-review-ui-ux.md` | 全体設計レビュー: 画面遷移・入力・オンボーディング・アクセシビリティ（Issue #2416） |
| `reports/2026-10-01_design-review-qa.md` | 全体設計レビュー: 自動テスト・QA シート・再検証・リリース判定（Issue #2417） |
| `reports/2026-10-01_design-review-release.md` | 全体設計レビュー: ビルド・署名・ストア・性能・権利・セーブ互換（Issue #2418） |
| `reports/2026-10-27_tutorial-kill-step-deadlock.md` | チュートリアルの敵撃破ステップで敵が1体足りず進めなくなる不具合の原因調査（無敵バフを確定ダメージが貫通） |
| `reports/2026-11-03_spec-query-eval.md` | 仕様書の窓口（spec_query）と全文検索を評価セット40問で比べた結果（#2396 段階3） |
| `reports/2026-11-11_gameplay-spec-coverage.md` | 現行仕様リスト47ページと主要ゲーム実行経路・公式サイト/ストア領域のページ別突合。記載不足、実装状態差分、判断待ち、未確認範囲をClaude向けに整理 |
| `reports/2026-11-11_asset-ledger-reconciliation.md` | アセット台帳（マスター・SE・BGM・ボイス）と Drive Export・Unity 参照名・CRI Cue 名の照合。旧称と誤表記の対応表、版違い、未制作、台帳の古い記述（Issue #2359 P7） |
| `reports/2026-11-11_july-review-leftovers.md` | 2026-07 コードレビューの残り 8 件の処置（直した 3 件・直さない理由・PC で行うシーン整理。Issue #2757） |
| `handoffs/2026-11-03_logic-graph-debugger-plan.md` | ゲームロジックをグラフ表示するデバッグウィンドウの実装計画（Unity 6.x の Graph Toolkit・GraphView の比較と決めてほしいこと） |
| `reports/2026-11-08_harness-context-budget.md` | ハーネスのコンテキスト・トークン消費の棚卸しと削減（読み込みタイミング・`/context` の実測・スキル選択の確認・Codex 委任プロンプト。Issue #2753） |
| `reports/2026-11-12_cli-launcher-and-spec-viewer.md` | CLIスクリプト（bat / command）を管理する Win32・C++ ツールと、仕様書の写しを表示する EditorWindow の設計検討（スクリプト一覧・管理者権限の評価・決定事項） |
| `reports/2026-11-24_killchord-conductor-design.md` | ScriptLauncher を全役職の管理アプリ KillChord Conductor に作り直す設計（名前・GUI と CLI の層・役職・画面・段階と決定事項） |
| `reports/2026-11-30_repository-root-restructure.md` | リポジトリ構成をルート統括型（KillChordUnity・KillChordCRI・Build・SinfoniaOperator・KillChordConductor）に変えた調査・決定・移行手順 |
| `reports/2026-12-02_lead-ops-and-memory-audit.md` | Ruleset・二段階 PR 照合、個人メモリ 29 件の仕分け、一時出力区分・QA 証跡・P12 整理の監査レポート |
| `reports/2026-12-02_build-layout-and-asset-budget.md` | Addressables `buildlayout.json` と `StreamingAssets` の実測解析・AAB 200 MiB 予算比較と削減方針 |
| `reports/2026-12-14_unity67-baseline.md` | Unity 6.7 移行前（6.3 時点）の rg 一括調査とベースラインテスト結果（移行計画書 01 の Step 1） |
| `reports/2026-12-14_unity67-auditor.md` | Unity 6.7 移行後の Project Auditor 結果（Critical・Error 0 件）と CoreCLR 移行メモ（移行計画書 03 の Step 2） |
| `reports/2026-12-27_drive-plans-status.md` | 個人タスクの実装計画書（12月9〜22日）を develop と突き合わせた済み・残り・待ちの一覧と NEW-11 の結論 |
| `reports/2026-12-27_asset-delivery-check.md` | 未納品アセット105件を Drive・Notion・リポジトリと突き合わせた結果と、担当職種別の回収リスト（NEW-18） |
| `reports/2026-12-27_symphonyframework-7.11-impact.md` | SymphonyFramework を 7.3.0 から 7.11.2 へ更新したときの影響と更新の手順案（NEW-13） |
| `reports/2026-12-27_cuesheet-split-proposal.md` | `CueSheet_0` の127キューの棚卸しと、用途別の分割案（NEW-15） |
| `handoffs/2026-12-02_rc-release-and-exhibition-procedure.md` | RC タグ固定（`vX.Y.Z-rc.N`）・展示用コピー・署名済み Android ビルド確認手順 |
| `handoffs/2026-12-02_device-performance-baseline-protocol.md` | 実機性能基準計測（`#2100`）の端末確定・5 シナリオ計測プロトコルと記録テンプレート |

## 旧置き場から移したもの（Issue #2081）

命名規則より前に作られたため、ファイル名は元のまま（日本語名・日付が末尾）にしている。

| 旧パス | 新パス |
| --- | --- |
| `Docs/AI資料まとめ/*.md` | `reports/`（同名ファイル） |
| `Docs/AI資料まとめ/仕様更新ドラフト_2026-08-03/` | `handoffs/仕様更新ドラフト_2026-08-03/` |
| `Docs/` 直下の調査・差分分析・発注書・権利確認一覧（5 件） | `reports/`（同名ファイル） |
| `Docs/` 直下の引継ぎ資料・計画・Notion 下書き（9 件） | `handoffs/`（同名ファイル） |
| `Docs/アセット名リスト_命名規則提案.md`・`Docs/用語集_追加候補.md` | `Docs/AI資料まとめ/` の同内容ファイルと重複していたため削除し、`reports/` 側に一本化 |
| `Docs/RuntimeAudit/` | `analysis/runtime-audit/2026-09-17_runtime-scripts/report/` |
| `spec/analysis/2026-09-06/` | `analysis/anatomia-augur/2026-09-06_symphony-kill-chord/spec/` |

