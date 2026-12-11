# SymphonyKillChord プログラマー研修環境

このフォルダ（`Assets/Training/`）は、本番コード（`Assets/Scripts/` 等）から完全に隔離された研修専用領域である。
設計正本は設計計画書（`unity_training_design.md`）、コーディング規約・レイヤー構成は [DesignPhilosophy.md](../Scripts/DesignPhilosophy.md) / [CodeGuidelines.md](../Scripts/CodeGuidelines.md) を参照する。

## 起動手順

1. `develop` ブランチから `feature/training/<自分の名前>`（例: `feature/training/yamada`）を1本作成する。以降、第16章の最終実践課題まで**このブランチを切り替えずに**地続きで進める。
2. Unity Editor で本プロジェクト（`KillChordUnity`）を開く。
3. `Assets/Training/Scenes/TrainingSandbox.unity` を開き、Play して赤エラーが0件であることを確認する。
4. 章ごとの演習シーンは `Assets/Training/Scenes/Basics/Ch0X_*.unity` を使用する。
5. 章・ワークの区切りごとに `[Ch01] Rotator実装` のようなコミットを積み上げる。

## 禁止事項

- `Assets/Training/` 配下から本番コード（`Assets/Scripts/` 等）・本番アセットを参照しない（Zero Production Coupling）。
- `Assets/Training/` 配下に `Resources/` フォルダを作らない。Addressables グループへの登録も禁止。
- `Assets/Training/Scenes/` 配下のシーンを Build Settings に登録しない。
- 研修用ブランチ（`feature/training/<名前>`）を `develop` へマージしない。
- `Assets/Training/Scripts/Solutions/` は解答例専用。通常はコンパイル対象外（`SYMPHONY_TRAINING_SOLUTIONS` 未定義時）。

これらは `TrainingBuildGuard.cs`（ビルド前チェック）と `TrainingIsolationGuardTests.cs`（EditMode テスト）で自動検証される。

## ブランチ運用

- 1人1ブランチ・地続き進行。`feature/training/<自分の名前>` を第0章で作成し、第16章まで同一ブランチで作業する。
- `develop` へのマージは厳禁。PR ドラフト作成までを演習範囲とする（第14・15章）。

## 構成

詳細は [Docs/CurriculumIndex.md](Docs/CurriculumIndex.md)（全17章とシーン・スクリプト対応表）、[Docs/ArchitectureChecklist.md](Docs/ArchitectureChecklist.md)（セルフレビュー用チェックリスト）、[Docs/MigrationNotes.md](Docs/MigrationNotes.md)（旧パス記載からの一本化対応表）を参照する。
