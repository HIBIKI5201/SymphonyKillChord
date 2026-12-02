# 実機性能基準計測プロトコル（#2100）

対象 Issue: `#2100`
決定事項（2026-10-14 / 2026-10-16）:
- Android 下限端末は「チームが持っている一番古い Android 端末（メンバー確認で確定）」、Windows は「開発機の代表機」とする。
- 性能は公開を止める必須条件にはしないが、基準計測値をもとに最適化計画（`#2094`〜`#2099`）の優先度を決める。

---

## 1. 事前準備（メンバー確定・計測環境）
1. **対象端末の確定**:
   - チームへ所持 Android 端末（機種名・SoC・RAM・OS バージョン）を確認し、最古・最低スペック端末を「基準下限 Android 機」として記録する。
   - Windows 開発機から 1 台を「代表 Windows 機」として記録する。
2. **ビルドの準備**:
   - `DevicePerformanceBenchmarkLogger`（`KillChord.Develop` 所属、`DEVELOPMENT_BUILD || UNITY_EDITOR` 限定）を検証シーンまたは開発用ブートに配置した **Development Build**（Android: `Release_Dev_Android` / Windows: `Release_Dev_Windows`）でプロファイル計測を行う。
   - ユーザー体感・最終フレームレートの判断は、同コミットの **Release（Master）相当ビルド**（`Release_Master_Android` / `Release_Master_Windows`）と併記して行う（`#2079` 連携）。

---

## 2. 計測シナリオ（共通 5 項目）
各端末で以下を同じ操作条件で計測し、結果を `Application.persistentDataPath/perf-reports/` から回収して `python KillChordConductor/Tools/perf/summarize_perf_report.py` で集計表にする。

| # | シナリオ名 | 計測条件・時間 | 主な観測指標 |
| --- | --- | --- | --- |
| 1 | `TitleToHome` | タイトル起動〜ホーム画面操作可能まで（コールド起動） | ロード秒数、初回スパイク最大 ms、メモリ使用量 |
| 2 | `HomeIdleAndSwitch` | ホーム画面での待機＋ステージ選択・スキルツリー往復（60 秒） | avg / p95 / p99 フレーム時間、UI メモリ増分 |
| 3 | `NormalBattle` | 序盤標準ウェーブの通常戦闘（120 秒、同一スキルローテーション） | avg / p50 / p95 / p99 フレーム時間、GC Alloc/frame、SetPass/DrawCalls |
| 4 | `HeavyBattle` | 敵多数同時出現・エフェクト集中場面（120 秒） | p95 / p99 / max フレーム時間、Audio 遅延体感、サーマル挙動 |
| 5 | `Endurance20Min` | 20 分以上の連続戦闘＋ステージ再入場（5 回以上） | 開始 2 分後 vs 18 分後の avg/p99 比較（サーマル劣化）、Peak Memory 推移（リーク有無） |

---

## 3. 記録項目テンプレート（レポート提出用）

```markdown
### 計測環境
- ビルド版 / コミット SHA:
- 端末名 / OS / SoC / RAM:
- Graphics API / Quality Level / 解像度:
- 配布サイズ（AAB / APK / ZIP 実測）:

### シナリオ別結果（`summarize_perf_report.py` 出力を貼付）
| シナリオ | 平均FPS | Frame ms (avg/p50/p95/p99/max) | Peak Mem (MB) | GC Alloc/f (KB) | Load (s) |
| --- | ---: | --- | ---: | ---: | ---: |

### 所見・#2094〜#2099 への反映事項
- ボトルネック（CPU Main / Render / GPU / GC / Memory / サーマル / CRI 音声遅延）:
- 優先対応する最適化 Issue:
```
