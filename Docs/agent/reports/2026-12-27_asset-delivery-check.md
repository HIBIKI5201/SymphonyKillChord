# 未納品アセット105件の突き合わせと回収リスト（2026-12-27）

12月9日の納品確認リスト105件を、Drive・Notion のアセットステータスリスト・リポジトリの現在の状態と突き合わせた結果。アセットの実体とコードは変更していない。Notion の進行度は、この報告をもとに3件を更新した。

## 結論

- Drive の `03_Art` には、12月8日以降に追加または更新されたファイルが無い。Drive だけで見ると、105件の状態は12月9日と同じである。
- 未納品・要対応の42件のうち、これから制作が必要なものは18件である。拍子アイコン6種は別に数える。残りは、書き出しや Unity への接続、控えの保管、台帳の修正で解消できる可能性がある。
- 元データが無い63件のうち、回収を依頼するものは46件である。残り17件は、元データの要否を先に決める。

Drive は作成日時と更新日時で確かめた。フォルダーの間を移しただけのファイルは、日時が変わらないため見つけられない。

## 未納品・要対応の42件

| 区分 | 件数 | 確認リストの番号 |
|---|---|---|
| 解消済み。確認リストの記述だけが古い | 3 | 12、21、24 |
| Unity で使っているが、Drive に控えが無い | 4 | 5、8、14、20 |
| Notion では実装済みなどだが、納品物を特定できない | 12 | 4、6、7、9、10、15〜19、36、37 |
| 書き出しデータだけが無い | 2 | 1、2 |
| 音はあるが、Unity で鳴らしていない | 1 | 13 |
| 制作が必要 | 18 | 3、11、22、23、25〜35、38、40、41 |
| 拍子アイコン6種（43〜48番）と同じもの | 1 | 39 |
| 対象から外す候補 | 1 | 42 |

### 根拠を確かめたもの

| 番号 | アセット | 現在の状態 |
|---|---|---|
| 5 | ホーム画面の待機モーション | `HomeCharacterIdle.controller` が `Symphony_HGpose_0425.fbx` を使っている |
| 8 | スキル発動エフェクト | `SkillEffect_skill_*` のプレハブが12個ある |
| 11 | カーソル移動音 `SE_Cursor` | `CueSheet_0.acb` に無い |
| 12 | 出撃音 `SE_Sortie` | 出撃ボタンの `ui-se-sortie` につながっている |
| 13 | 被ダメージ音 `SE_Symphony_Damage_Light`、`_Heavy` | `CueSheet_0.acb` にあるが、`Player.prefab` は `SE_Hit_Normal` を鳴らしている |
| 14 | クロスヘア | 画像7枚を `InGameCanvas` とシェーダーグラフで使っている |
| 20 | スマートフォンの操作ボタン | 攻撃ボタンとスティックの画像を `SmartphoneCanvas` で使っている |
| 21 | ステージ演出の Timeline | `Arts/Animation/Timelines` にある。Unity の中で作るもので、Drive への納品物ではない |
| 24 | アプリアイコン | `ProjectSettings` に設定済み |
| 36 | ミッション用のウィンドウ | 作戦画面で `UI_Mission_Back.png` を使っている。同じものかは確認が要る |
| 37 | ダメージ表示フォント | `Anton-Regular` が Unity にある。参照しているアセットは見つからなかった |

## 担当職種別の回収リスト

### 2Dデザイナー

- 書き出し: `KeyVisual_Main`、`Goods_Prelude`。元データの PSD は納品されている。
- 制作: `CHS_Soldier14`、`CHS_Voronov`、`EMB_Kapellmeister`、`UI_StoreBanner`、研究所の背景画、研究画面。
- 元データ（10件）: `CHS_Prelude`、`CHS_Symphony`、`CHS_Triad`、`ENV_BG_Home`、`ENV_BG_Camp`、`ENV_BG_City`、`EMB_ZeroDivide`、`ShaderTexture_AttackDecal`、`Tarpaulin_01`、`Tarpaulin_02`。

### UIデザイナー

- 制作: 拍子アイコン6種、`UI_BuffDebuffIcon`、スキルツリーノードフレーム。
- 控えの保管: `UI_Crosshair`、スマートフォンの操作ボタン。
- 所在の確認: `UI_CommandHistoryPrediction`、`UI_ComboCounter`、`UI_HealthBar_Player`、`UI_HealthBar_Enemy`、リザルト用テキストボックス、`UI_MissionWindow`、`Anton-Regular`。
- 元データ（18件）: `UI_SelectionFrame`、`UI_Tutorial`、`UI_DamageCritical`、`UI_Additional`、`UI_Strategy`、`UI_Clear`、`UI_ButtonFrame`、`UI_Save`、`UI_OutGame_Button`、`UI_SkillEnhance`、`UI_ControllerIcon`、`UI_StatusIcon`、`UI_Reset`、`UI_SkillIcon`、`UI_OutGame_Panel`、`UI_TextBox`、`UI_ScenarioButton`、`UI_InGame_HUD`。

### キャラモデラー

- 制作: グレネードランチャー、機関銃。
- 控えの保管: `MOT_IdleHome`。
- 所在の確認: `CHM_Infantry`、`MOT_IdleBattle`、一般兵モーション3種。
- 元データ（9件）: `CHM_Symphony`、`WPN_LeverActionRifle`、`WPN_Revolver`、`WPN_SniperRifle`、`WPN_AssaultRifle`、`MOT_Move_Player`、`MOT_Skill_Rifle`、`MOT_Skill_HandGun`、`MOT_Dodge_Player`。

### 背景モデラー

- 制作: `VEH_Car_Generic`。
- 元データ（9件）: `ENV_Building`、`ENV_Prop_Sandbag`、`ENV_Building_CenterTower`、`ENV_Prop_FlakShell`、`ENV_Prop_Rubble`、`ENV_Prop_BarbedWire`、`ENV_Prop_WeaponBox`、`VEH_MilitaryTruck`、`VEH_Helicopter`。

### エフェクト

- 制作: `VFX_Dodge`、`VFX_Knockback`、`VFX_FieldFogDust`、背景崩落。
- 控えの保管: `VFX_Skill`。
- 所在の確認: `VFX_EnemyDefeat`、`VFX_EnemyAttackRange`。

### サウンド

- 制作: `SE_Cursor`、薬莢が落ちる音、タイトル音。

## 拍子アイコン6種

`SkillInputProgressUIConfig` のアイコンは、1・2・3・4・6・8拍子とも未設定である。Drive の納品確認リストに、43〜48番として追加した。

Notion のアセットステータスリストにある「ノード」（担当 UI、未着手）が、コマンド履歴に出す同じ6種を指している。そのため Notion に新しい行は足さず、納品確認リストの39番「ノード（バトルパート）」は43〜48番にまとめた。

見分け方の条件は、資料の間で食い違っている。レビュー資料は、色が無くても形で見分けられることを求めている。Notion の「ノード」には、見た目での差分変更は2種類までとある。どちらにするかが決まるまで、制作を依頼しない。

## Notion の更新（反映済み）

| 対象 | 更新前 | 更新後 | 理由 |
|---|---|---|---|
| 出撃音 | 未着手 | 実装済 | 出撃ボタンにつながっている |
| アプリアイコン | 未着手 | 実装済 | ビルド設定に入っている |
| キャンプ 背景画 | 未着手 | 完成 | Drive に書き出し画像が納品されている。Unity にはまだ無い |

## 判断が必要なこと

- 拍子アイコン6種を、形でも見分けられるようにするか、見た目の差分を2種類までにするかを決める。
- エフェクト15件は、プレハブだけが納品されている。Unity の中で作ったものに、元データの納品を求めるかを決める。
- `UI_Placeholder` と `UI_Demo_HomePageQR` は、仮の素材と QR コードである。元データの対象から外すかを決める。
- 「銃火器アセット」は、武器ごとの銃声の親項目に見える。対象から外すかを決める。
