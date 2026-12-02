# Build Layout 解析・AAB 200 MiB 予算分析レポート（2026-12-02）

対象 Issue: `#2415`（P5, P8）、`#2362`（P8）
解析ツール: `python KillChordConductor/Tools/build-layout/analyze_build_layout.py`

---

## 1. 実測サマリー（ローカル Android `buildlayout.json` + `StreamingAssets`）

直近のローカル Android Addressables ビルド出力（Unity `6000.3.10f1`、Addressables `2.9.1`、`2026-11-30` 時点）と `KillChordUnity/Assets/StreamingAssets` の実測集計は次の通り（IL2CPP ネイティブコード・エンジンランタイムは含まない下限値）。

| 区分 | サイズ | 備考 |
| --- | ---: | --- |
| Addressables 合計 | `166.66 MiB` | `GameData.Shared` `161.44 MiB` + `GameData.Release` `5.10 MiB` + BuiltIn/Localization `0.12 MiB` |
| StreamingAssets 合計 | `97.62 MiB` | `Title/GamePV.mp4` `80.06 MiB` + `CueSheet_0.acb` `17.42 MiB` + CSV/Credits `0.14 MiB` |
| **合算（コード除く下限）** | **`264.28 MiB`** | **200 MiB 上限に対して +64.28 MiB 超過**（コード・Unity ランタイムを加えるとさらに増える） |

---

## 2. 内訳詳細

### 2.1 バンドル別サイズ
| Group | 圧縮 | ファイルサイズ | Explicit | 依存アセット |
| --- | --- | ---: | ---: | ---: |
| `GameData.Shared` | Lz4HC | `161.44 MiB` | 52 | 608 |
| `GameData.Release` | Lz4HC | `5.10 MiB` | 3 | 93 |
| `(BuiltIn)` (`unitybuiltinassets` + `monoscripts`) | Lz4HC | `0.09 MiB` | 0 | 1 |
| `Localization-*`（4 バンドル合計） | Lz4HC | `0.03 MiB` | 14 | 0 |

### 2.2 非圧縮依存アセット種別内訳と主要容量要因
- **Texture（非圧縮合計 `285.95 MiB`）**:
  - `Assets/AssetStoreTools/Soldiers-Pack/Textures/` や `Assets/Arts/Models/Weapons/SMG/` の 1 枚あたり `2.38 MiB`（2048×2048 相当の未縮小テクスチャ群）が多数 `GameData.Shared` に引き込まれている。
  - 2026-10-16 決定に基づき、Android では ASTC 圧縮＋用途別最大サイズ（キャラ/武器/背景/UI 別 Import Preset）で `1024` / `512` へ抑えることで大幅削減余地がある。
- **Fonts（`KosugiMaru-Regular SDF.asset` `6.04 MiB` + `KosugiMaru-Regular.ttf` `3.40 MiB`）**:
  - `GameData.Release` 側の主因。Dynamic Font Atlas と TTF 同梱の要否を確認する。
- **StreamingAssets（`97.62 MiB`）**:
  - `Title/GamePV.mp4` 単体で **`80.06 MiB`** を占めている（Android 向けに解像度・ビットレート最適化、または Play Asset Delivery 切り出しの第一候補）。
  - `ScenarioAuthoring/develop/*.events.csv`（`0.04 MiB`）が `StreamingAssets` に置かれているため、Master ビルド時の除外要否も確認する。

### 2.3 重複梱包アセット（`DuplicatedAssets`: 2 件）
1. `Assets/Level/Data/Master/OutGame/StageSelect/Mission/EnemyMissionKeyAsset.asset`（`5e72162da6cb4a54fb6e019bf90f79c3`）
2. `Assets/Arts/TextAssets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader`（`fe393ace9b354375a9cb14cdbbc28be4`）
- `GameData.Shared` と `GameData.Release` の両方に暗黙重複しているため、`GameData.Shared` 側への Explicit 登録または参照整理で解消する。

---

## 3. 200 MiB 予算達成に向けた実施手順
1. **Build Layout の全 PF/バリアント取得（PR #1 / #2 で自動化）**:
   - `AutoBuildExecuter.cs` がビルドごとに `buildlayout_<Profile>.json` を出力し、`BuildAndRelease.yml` が Artifact として保存する。
   - Android / Windows × Demo / Release の 4 パターン取得後、`analyze_build_layout.py <layout1> <layout2> ... --streaming-assets KillChordUnity/Assets/StreamingAssets` で横比較する。
2. **Import 設定監査と用途別 Preset 適用（デザイナー画質承認後）**:
   - Unity Editor のメニュー `KillChord/Asset Audit/Export Import Audit Report` で、最大サイズ超過・Android override 未設定・Read/Write 有効アセットを一覧化する。
   - `KillChord/Asset Audit/Generate Standard Import Presets` で標準 `.preset` を生成し、UI・3D テクスチャ・法線・キャラモデル・モーションへ順次適用する。
3. **大容量 2 箇所の削減または PAD 分離**:
   - `Title/GamePV.mp4`（80.06 MiB）の再エンコード（モバイル適正解像度/ビットレート化）または Play Asset Delivery（Install-Time / Fast-Follow）分離。
   - `Soldiers-Pack` / `SMG` 等 2048 テクスチャの Android ASTC＋maxSize 制限（512〜1024）による `GameData.Shared` 圧縮。
   - 上記で AAB 本体 200 MiB 以内に収まらない場合は、2026-10-16 決定どおり **Play Asset Delivery** へ分割する。
