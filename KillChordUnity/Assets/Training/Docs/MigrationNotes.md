# 旧パス記載からの一本化対応表

既存の研修テキスト内に残る旧パス記載は、以下のとおり `Assets/Training/` 配下へ読み替える。

| 旧パス記載 | 新パス |
| :---- | :---- |
| `Assets/Scripts/TrainingSample/` | `Assets/Training/Scripts/Sample/` |
| `Assets/Scenes/Training/` | `Assets/Training/Scenes/` |
| `Assets/ScriptableObjects/Training/` | `Assets/Training/ScriptableObjects/` |

名前空間 `KillChord.Training.Sample.<Layer>` はパス移行前後で変更しないため、研修テキスト内の C# コード（`using` / `namespace`）は破綻しない。

研修テキスト本文中に上記以外の旧パス記載を見つけた場合は、このファイルに追記してから本文側の修正を検討する。
