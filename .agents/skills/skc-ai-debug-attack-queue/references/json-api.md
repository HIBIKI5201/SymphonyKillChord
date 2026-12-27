# Editor QA JSON API v1

Unity CLI の専用コマンド `unity command skc_qa <name>`（KillChord.Editor.AIDebugPlay.AIDebugQaCliCommands）で呼ぶ。引数は `--` の後に書く。

| コマンド | 引数 | 呼び出し先 |
|---|---|---|
| snapshot | --include-ui | AIDebugQaApi.GetSnapshotJson |
| button | --id、--path | AIDebugQaApi.InvokeButton |
| attack_enqueue | --queue、--prime、--run-id、--deadline-seconds | AIDebugAttackQueue.Enqueue |
| attack_status | --include-diagnostics | AIDebugAttackQueue.GetStatusJson |
| attack_cancel | --run-id、--force-release | AIDebugAttackQueue.Cancel |
| monitor_start | --run-id、--duration-seconds | AIDebugQaMonitor.Start |
| monitor_status | なし | AIDebugQaMonitor.GetStatusJson |
| monitor_stop | --run-id | AIDebugQaMonitor.Stop |
| player_invincible、enemy_invincible | --enabled | AIDebugStateOverrides.SetPlayerInvincible、SetEnemyInvincible |
| player_health、player_barrier、player_attack_multiplier | --value | AIDebugStateOverrides.SetPlayerHealth、SetPlayerBarrier、SetPlayerAttackMultiplier |
| state_clear | なし | AIDebugStateOverrides.Clear |

どのコマンドも `--expected-assets-path` を受け取り、Editorが別のプロジェクトを開いていれば拒否する（付属のスクリプトは必ず渡す）。要求を拒否したときも終了コードは0なので、成否は応答JSONの `success` で判断する。`--format json` では応答JSON全体が1つの文字列として返る。

専用HTTPサーバー、RuntimeのAPI、ビルドへの組み込みは追加しない。

## スナップショット

GetSnapshotJson(bool includeUi = true) は同一のEditor呼び出し内で値をコピーする。Unityメインスレッドから呼ぶ。

- メタデータ: schemaVersion=1、success、environment=UnityEditor、projectPath、capturedAtUtc、frame、editorTimeSeconds、gameTimeSeconds、isPlaying、isEditorPaused、timeScale、activeScene、scenes。
- sections内の各項目: {available:true,value:{...}} または {available:false,reason:"..."}。
- successは応答取得を表す。QA合格や全セクションの取得成功ではない。

| セクション | 主な値 | 制限 |
|---|---|---|
| player | ID、HP、最大HP、バリア、死亡、無敵、位置、攻撃硬直・クールダウン、入力抑制 | Controller未初期化の値はnull |
| rhythm | BPM、音源時刻、現在拍、Just範囲、判定定義、拍種・時刻・Attack/Dodge履歴 | 既存リングバッファ範囲。isJustWindowAtCaptureは取得時点の窓であり過去入力の判定ではない |
| mission | 名称、目標文、経過秒、目標段階、終了理由、撃破、被ダメージ、コンボ、行動種別別回数 | endReasonとisFinishedで勝敗・進行中を区別 |
| targets | 現在対象ID、登録対象の位置・生存・HP | 最大256件。totalとtruncatedを確認 |
| sequence | isBattlePaused | Editor一時停止とは別 |
| save | 装備IDの順序、研究ポイント、解放ID、クリアステージと評価ID、チュートリアル段階、音量 | 読み込み済みキャッシュのコピー。ディスク保存・暗号化・強制終了復旧は未検証。個別スキルレベルはこの公開データに存在しない |
| ui | ボタンID・階層パス・操作可否、TMP/uGUIテキスト | 各一覧最大256件、各テキスト2048文字。遮蔽・Canvas alpha・画面外・クリック位置は判定しない |
| debugStates | プレイヤー・敵の無敵、プレイヤーの与ダメージ倍率、このPlayで状態付与を使ったか | usedInThisPlayがtrueなら、HP・ダメージ・勝敗は補助付きの結果 |
| observedCombat | runId、記録中か、イベント列と件数 | monitor開始以後のみ。停止後は最後の観測履歴を返す |

observedCombat.value.recentEvents:

- attackBeat: 成立した拍種。
- attackJudgment: 実際の成立Signalが通知した拍数とJust成否。
- attack: 武器名と初撃の命中有無。多段ヒット全体の命中数ではない。
- skill: 実行が成立したスキルID。効果成功はHP・ダメージ等で別途確認。
- enemyDamage: 対象ID、ダメージ、クリティカル、Just、攻撃種別。
- playerDamage: プレイヤー被ダメージ。

最大128イベント。総sequence・破棄件数・種別別件数を保持する。ポーリング間に上限を超えると全イベントは復元できない。欠落を成功扱いしない。

## 観測

AIDebugQaMonitor.Start(runId, durationSeconds)、GetStatusJson()、Stop(runId)を公開。UUIDと1～3600秒を指定し、同時観測と他IDの停止を拒否する。

約1秒ごとのゲームフレーム差分÷Editor実時間を計測する。minimumSampleFpsは区間FPSの最小値であり、最も遅い1フレームの逆数ではない。Editor一時停止中は計測から除外するが、期限は実時間で進む。ゲーム内ポーズはスナップショットで別途記録する。

メモリはProfiler.GetTotalAllocatedMemoryLong()。Editor全体のUnity割当であり、OSプロセスメモリでも製品ビルドの使用量でもない。JSON取得自体の負荷も含む。製品の60/30 FPS基準をこの値だけで合格にしない。

警告/エラーは累計と直近32件（メッセージ・スタック各2048文字）を保存する。Assembly Reload・PlayMode終了はInterrupted。リロード後はSessionStateの直前結果を返し、自動再開しない。

## 状態付与

プレイヤーの無敵は、回避の終了で外れないようEditorの更新ごとに付け直す。敵の無敵は既存のEnemyInvincibilityRegistryを使い、後から出現する敵にも付く。ミッションの手順が敵の無敵を切り替えるステージでは、その指示で上書きされる。HPの変更は回復とHP消費として行うので、被ダメージには数えない。死亡と蘇生はできない。

プレイヤーの無敵と倍率は付与したプレイヤーだけに効き、ステージの読み直しとPlay終了で消える。応答は付与後のdebugStatesとplayerを含む。

## 操作と結果

攻撃キューの状態には`cleanupPending`と`diagnostics`を含む。`diagnostics`はゲーム用入力更新数/種別、成立待ち時間、押下状態、基準攻撃かどうか、`environment`内の入力抑制/クールダウン/Mouse/フォーカス/停止状態を返す。`environment`は失敗時と`GetStatusJson(true)`（CLIの`status --verbose`）でだけ取得し、通常のポーリングでは`null`になる。失敗後は失敗直前のコピーを保持する。`mouseButtonPressedAtCapture`は取得時に有効な入力バッファの値であり、Editor更新から取得した場合はゲーム側の状態を証明しない。

`cleanupPending:true`は、キャンセルまたは失敗時の押下を次のゲーム用入力更新で解放する必要がある状態。解放待ちでも新規キューは受け付け、その最初のゲーム用入力更新で前の押下を解放してから次の押下に進む。一時停止を解かずに解放する場合は`Cancel(runId, true)`（CLIの`cancel --force-release`）で即時に解放する。この経路は攻撃Actionの解放通知が省略される場合があり、直後の実クリックが1回無視されうる。PlayMode終了・Reload時は終了処理で残った押下を解放する。操作成功だけで入力解放済みとせず、最新の状態を確認する。背景: [基準攻撃の通知待ち不具合](known-issues.md)。

buttonはButton.onClickの発行。completionVerifiedとinputDeviceVerifiedはfalse。操作後の状態を別途読む。状態取得APIに操作を混ぜない。

runは標準出力にJSON、診断を標準エラーへ出す。通信/API拒否・観測失敗・キャンセル・後始末失敗では非ゼロ終了。終了コード0もQA合格ではない。summary.jsonのqaVerdictは常にUnverified。

`run --expect "パス==値,パス>=数値"` は、最後のスナップショットの値を条件と比べ、summary.jsonの`expectations`に期待・実際・結果（Met、NotMet、値が取れなければMissing）を残す。Met以外が1つでもあれば非ゼロ終了。条件の成否だけを表し、QAシートの合否は人が決める。

リズムの時間制御はEditor内で行う。Nodeの待機は観測頻度だけに使用する。
