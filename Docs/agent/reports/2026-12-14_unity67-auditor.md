# Unity 6.7 移行後の Project Auditor 結果と CoreCLR 移行メモ

- 実施: 2026-12-14、Unity 6000.7.0f1、com.unity.project-auditor-rules 3.2.0。`unity command diagnostics run_audit` で全カテゴリを走査した（移行 PR #2996・#3008 が develop に入った状態）
- 手順: Drive 計画書「03_CI・セットアップ更新・最終検証」Step 2 の 2（Project Auditor）。CSV はリポジトリに入れず、件数と自社分の内訳だけをここに残す
- 結論: **Critical・Error は 0 件**。計画書の「Upgrade タブの重大指摘をすべて解消」は、対象が無いので対応不要。CoreCLR 移行の指摘は、将来の Unity 7 移行のメモとして下に残す。この PR ではコードを直さない

## 件数

| 重要度 | 件数 | 内容 |
| --- | --- | --- |
| Critical / Error | 0 | — |
| Major | 29 | すべて AssetStoreTools・TextMesh Pro 付属の素材。内訳は下表 |
| Moderate | 4,885 | 大半はテクスチャ・メッシュのメモリ最適化（Memory 領域） |
| Info | 6,674 | 大半はコードの静的フィールド関係（Memory・CoreCLR 領域） |
| Hidden | 1 | — |
| 合計 | 11,589 | |

## Major 29 件

| ID | 件数 | 内容 | 場所 | 扱い |
| --- | --- | --- | --- | --- |
| PAA2004 | 18 | Built-in RP の `UnityCG.cginc` を含むシェーダー | TextMesh Pro 付属シェーダー（`Assets/Arts/TextAssets/TextMesh Pro/Shaders`）、ParticlePack・WarFX・Kevin Iglesias のデモ | URP 移行の指摘。TMP の標準シェーダーは URP でも動くため対応しない |
| PAA2001 | 4 | Surface シェーダー | TMP の Surface 版、ParticlePack のデモ（`Custom/Ice`・`Custom/Respawn`） | 同上。使われているかは未確認 |
| PAA2002 | 2 | 固定機能シェーダー | `TMP_Bitmap-Mobile`、WarFX `WFX_S Particle Add A8` | 同上 |
| PAA2003 | 1 | GrabPass | ParticlePack `Custom/Ice` | 同上 |
| PAA6001 | 4 | パーティクルが使うメッシュに Read/Write が無い | `Assets/AssetStoreTools/Free Slash VFX` のモデル | ビルドでメッシュ形状のパーティクルが出ない恐れがある。Free Slash VFX をゲームで使っているかは未確認 |

いずれも 6.7 移行で新しく生じたものではなく、移行前からある素材の指摘。

## Upgrade 領域（175 件、すべて Moderate 以下）

| 内容 | 件数 | 自社コード・素材の該当 |
| --- | --- | --- |
| 組み込みメッシュ（Plane・Quad）の MeshCollider に事前ベイクが無い（PAA6014） | 約 70 | シーン・プレハブ。大半は AssetStoreTools のデモ |
| `FindObjectsByType(FindObjectsSortMode)` が非推奨（PAC0194） | 14（自社 11） | `PersistentEntryPoint.cs:228`、`SceneTransitionInitializer.cs:55,362`、`OutGameSceneInitializer.cs:153,208`、`OutGameScenarioSceneInitializer.cs:99`、`StageEffectInitializer.cs:43`、`EnemyInitializer.cs:224`、`IngameComposition.cs:201`、`SkillEffectDemoBoot.cs:155`、`DebugWorldTitleEntry.cs:80`。引数の `FindObjectsSortMode.None` を外せば直る |
| Localization の Smart Strings が SmartStrings モジュールへ移動（PAC0194） | 自社 7 | `InputDeviceLocalizationVariable.cs:38,40,114,116`、`InputGlyphTextFormatter.cs:57,89`。`Unity.SmartStrings.*` へ名前空間を移す |
| CRIWARE の `CriAtomExLatencyEstimator` が非推奨 | 4 | AssetStoreTools 内。CRIWARE 側の対応待ち |
| 削除済みの Enlighten Baked GI・非推奨の Progressive CPU を使うシーン（PAA8000） | 3 | `BuildTestScene.unity` とデモシーン |

自社の警告 18 件は、ほかのスレッドの作業範囲（`Assets/Scripts`）と重なるため、この PR では直していない。直すときは機械的な置き換えで済む。

## CoreCLR 移行メモ（Unity 7 向け）

CoreCLR 領域の指摘は 218 件。

| ID | 件数 | 内容 | 推奨 |
| --- | --- | --- | --- |
| UAL0013 | 145 | 静的メンバーが、コード再読み込みや Play 開始で初期化されない | 再初期化が必要なら `[AutoStaticsCleanup]` を付け、その型と外側の型を `partial` にする。値を保つなら `[NoAutoStaticsCleanup]` |
| UAL0010 | 62 | 上の静的メンバーを持つ型自体の指摘 | 同上 |
| PAC2018 | 11 | .NET Framework 向けにビルドされた DLL | netstandard2.1 版へ差し替える。対象は `Unity.Localization.ThirdParty.Editor`・`nunit.framework`・Plastic（`Unity.Plastic.Antlr3.Runtime`・`log4netPlastic`）・AI Assistant 系（`*_AIA`）・Pipeline 系（`UnityPipeline.System.*`）で、すべてパッケージ同梱 |

場所の内訳は AssetStoreTools 105、自社 `Assets/Scripts` 75、`DevelopProducts` 24、パッケージ 11、その他 3。

自社コードで件数の多いファイル（Domain Reload 無効の現在の設定 `m_EnterPlayModeOptions: 3` では、Play をまたいで静的状態が残る箇所でもある）:

- `4.View/InGame/Skill/Effect/Placement/SkillEffectPlacementResolver.cs`（7）
- `4.View/OutGame/Navigation/NavigationFocusVisibility.cs`（6）
- `6.Composition/Persistent/Savedata/LegacyDataIdMigration.cs`、`6.Composition/OutGame/Tutorial/OutGameScreenGuideRunner.cs`、`DebugWorld/Hub/DebugExperimentPanelView.cs`（各 4）
- `1.Domain/InGame/Music/SkillBgmSelectorTable.cs`、`5.InfraStructure/Persistent/Savedata/SaveDataCrypto.cs`（各 3）
- `2.Application/InGame/Buff/*Buff.cs` の 9 ファイル、`StatusEffect/DamageTakenIncreaseDebuff.cs`、`SkillEffect/InfectionDebuff.cs`（各 2）
- `0.Utility/Persistent/EventBus.cs`・`EventBusResetRegistry.cs`、`3.Adaptor/InGame/Target/TargetAreaQuery.cs`、`Shaders/SilToon/Runtime/SilToonShadowCaster/SilToonShadowCaster.cs` など（各 2）

多くは定数的な static readonly で、`[NoAutoStaticsCleanup]` で済む見込み。`EventBus` 系や `SaveDataCrypto` のキャッシュのように実行中に書き換わるものは `[AutoStaticsCleanup]` の候補。どちらにするかはファイルごとに判断が要る（未整理）。

## 計画書との差分

- 計画書は Project Auditor ウィンドウの Upgrade・Migrate to CoreCLR タブを想定しているが、Unity CLI の `diagnostics run_audit` で全カテゴリを走査し、CSV の Areas 列（`Upgrade`・`MigrationToCoreCLR`）で同じ範囲を抜き出した
- 走査のため `unity command editor set_auto_tick` を有効にした（設定は残る）
