# 全17章 シーン・スクリプト対応表

研修全体の設計根拠は設計計画書（`unity_training_design.md`）4章を正本とする。このファイルはシーン・配置場所の索引として使う。

## 第0章〜第7章（基礎・C#道具・NonAlloc ワーク）

| 章 | 演習内容 | 専用シーン | 配置パス |
| :---- | :---- | :---- | :---- |
| 第0章 | ブランチ作成・環境起動確認 | `Scenes/TrainingSandbox.unity` | `Notes/TrainingNote_<名前>.txt` |
| 第1章 | `Rotator` 作成＆ライフサイクル観察 | `Scenes/Basics/Ch01_MonoBehaviour.unity` | `Scripts/Basics/Workspace/Ch01/` |
| 第2章 | 計算ロジックのピュアクラス分離 | `Scenes/Basics/Ch02_PureClass.unity` | `Scripts/Basics/Workspace/Ch02/` |
| 第3章 | 仕様変更3ケースと6レイヤー振り分け | `Scenes/Basics/Ch03_GodObjectAntiPattern.unity` | `Scripts/Basics/Starters/`, `Notes/TrainingWork_Ch03_<名前>.md` |
| 第4章 | DI 注入＆モック切替 | `Scenes/Basics/Ch04_AbstractionAndDI.unity` | `Scripts/Basics/Workspace/Ch04/` |
| 第5章 | カウントダウン `UniTask`＆安全キャンセル | `Scenes/Basics/Ch05_AsyncAndAwaiter.unity` | `Scripts/Basics/Workspace/Ch05/` |
| 第6章 | `ReactiveProperty` スコア更新＆購読解除 | `Scenes/Basics/Ch06_EventDriven.unity` | `Scripts/Basics/Workspace/Ch06/` |
| 第7章 | Profiler 計測による GC Alloc 0 B 化 | `Scenes/Basics/Ch07_PerformanceNonAlloc.unity` | `Scripts/Basics/Workspace/Ch07/`, `Scripts/Basics/Diagnostics/` |

## 第8章〜第16章（6レイヤー貫通サンプル・フレームワーク・総合演習・最終実践課題）

| 章 | 演習内容 | 専用シーン | 配置パス |
| :---- | :---- | :---- | :---- |
| 第8章 | 10型の6レイヤー配置振り分け | `Scenes/TrainingSandbox.unity` | `Scripts/Sample/0.Utility/`〜`6.Composition/` |
| 第9章 | コンボリセット機能を全6層貫通で追加 | `Scenes/TrainingSandbox.unity` | `Scripts/Sample/` |
| 第10章 | 新依存追加と初期化・LIFO 破棄順確認 | `Scenes/TrainingSandbox.unity` | `Scripts/Sample/5.InfraStructure/`, `6.Composition/` |
| 第11章 | ScriptableObject 倍率追加と汚染防止 | `Scenes/TrainingSandbox.unity` | `ScriptableObjects/TrainingScoreConfigAsset.asset` |
| 第12章 | `Partitura` 登録/解除対＆`Fermata` ポーズ追従 | `Scenes/TrainingSandbox.unity` | `Scripts/Sample/6.Composition/` |
| 第13章 | 規約違反コードのリファクタ＆仕様キャッシュ検索 | `Scenes/TrainingSandbox.unity` | `Scripts/Work/Ch13_Guidelines/` |
| 第14章 | ブランチ・PR先判定6ケース＆PRドラフト作成 | `Scenes/TrainingSandbox.unity` | `Scripts/Work/Ch14_TeamDev/` |
| 第15章 | 総合演習：ハイスコア記録＆新記録演出 | `Scenes/TrainingSandbox.unity` | `Scripts/Sample/`, `Prefabs/UI/TrainingHighScoreHud.prefab` |
| 第16章 | 最終実践課題：タワーディフェンスのスターターを読み解いて拡張 | `Scenes/Capstone/TowerDefenseCapstone.unity` | `Scripts/Capstone/0.Foundation/`〜`6.Composition/`、`ScriptableObjects/Capstone/`、`Prefabs/Capstone/` |

## 補足

- 研修シーンを Play する前に、Unity 上部のツールバーで「Scene Init」のチェックを外す。付いたままだと、開いているシーンが閉じられ、本編の `Persistent` シーンが始まる。この操作で変わる `Assets/Resources/SymphonyFramework/SceneLoadConfig.asset` はコミットせず、研修が終わったらチェックを戻す。
- 第1〜7章の受講者コードは章別名前空間 `KillChord.Training.Basics.Ch0X` に分離し、型名衝突を避ける。
- 第8〜15章は `Scripts/Sample/` 上で前章の実装にそのまま機能追加する。
- 第16章は、歩兵分隊だけで遊べるスターターが入っている。追加する機能と5日間の進め方は、Notion の「第16章 最終実践課題：タワーディフェンス開発」に従う。
- 解答例は `Scripts/Solutions/`（`SYMPHONY_TRAINING_SOLUTIONS` 定義時のみコンパイル）。
