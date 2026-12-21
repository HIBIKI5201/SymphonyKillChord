# コード規約

正本は Notion の「コード規定」。このファイルはその写しで、規則の番号（CG-xxx）も Notion と同じにする。食い違いに気付いたら Notion を正とし、このファイルを直す。

## 設定

- CG-001 cs, md, txtのファイルはUTF-8を使用する
- CG-002 AIもコードの実装・修正とPRの作成を行う。AIの変更を取り込むPRのレビューは人が行う。ブランチ・PRの運用はGitHub 運用規定の「AI エージェントの運用」（リポジトリの [AGENTS.md](../../../AGENTS.md)）に従う
  - 実装・修正は、依頼者がその作業を明示的に頼んだときに行う。レビュー・調査だけの依頼ではコードを変更しない（[AGENTS.md](../../../AGENTS.md#作業の許可範囲)）

## 順序

CG-010 クラス・構造体のメンバーは次の順に並べる。

1. **コンストラクタ**
2. **イベント (public events)**
3. **パブリックプロパティ**
4. **インターフェースプロパティ**
5. **パブリック定数(const/readonly)**
6. **パブリックメソッド**
7. **パブリックインターフェースメソッド**
8. **パブリックEnum定義**
9. **パブリックclass定義**
10. **パブリックStruct定義**
11. **定数 (const/readonly)**
12. **インスペクター表示フィールド ([SerializeField])**
13. **プライベートフィールド**
14. **Unityライフサイクルメソッド (Awake, Start, Updateなど)**
15. **イベントハンドラメソッド (プレフィックスがHandleのタイプ)**
16. **プロテクトインターフェース・仮想メソッド**
17. **プライベートメソッド**
18. **内部メソッド、抽出メソッド**
19. **プライベートEnum定義**
20. **プライベートclass定義**
21. **プライベートStruct定義**
22. **デバッグ機能**

## サマリー・コメント

- CG-020 全てのメソッドにはサマリーを付ける
- CG-021 パブリックなプロパティとイベントにはサマリーを付ける
- CG-022 プロパティ, イベント, フィールド変数かつ一行のサマリーは以下のように一行かつスペースを入れて書く
/// <summary> comment </summary>
- CG-023 クラス, メソッドまたは二行以上のサマリー以下のように改行してインデントを上げて書く
/// <summary>
///     comment1
///     comment2
/// </summary>
- CG-024 コメントは基本的に日本語を使用する
- CG-025 日本語の最後は「。」で終える
- CG-026 メソッド内の処理には適宜コメントを付ける
- CG-027 SerializeField属性を使用するフィールドには、TooltipAttributeでの説明を付ける。説明は日本語で書く
```csharp
[SerializeField, Tooltip("研究ポイント")]
private int _researchPoint;
```
- CG-028 クラスにもサマリーを付ける

## 命名規則

- CG-030 C#のフィールド変数はキャメルケースでプレフィックスに `_`
- CG-031 C#のクラス、プロパティ、メソッドはパスカルケース
- CG-032 C#の引数はキャメルケース
- CG-033 定数はアッパースネークケース。const だけでなく static readonly の定数も含む
```csharp
private const int MAX_STAGE_READY_WAIT_FRAME = 120;
private static readonly StatusEffectId EFFECT_ID = new("Skill07.AttackPowerIncreaseBuff");
```
- CG-034 イベントのプレフィックスは `On`
- CG-035 イベントハンドラのメソッド名はプレフィックスを `Handle` にする（Handle〇〇）。イベントを処理するクラスの名前はサフィックスを `Handler` にする（〇〇Handler）
```csharp
// メソッド名（EnemyAttackReservationUsecase.cs）
private void HandleReservedTimingReached()
// クラス名（TextEventHandler.cs）
public class TextEventHandler : IScenarioEventHandler<TextEvent>
```
- CG-036 インターフェースは `I` で始める
- CG-037 メソッドは動詞で始める
- CG-038 bool型のプロパティは `Is` または `Has` で始める
- CG-039 uxml, ussの命名はロウワーチェーンケース
- CG-040 名前空間は、レイヤーフォルダの先頭の番号を除いたフォルダ構成をそのまま反映する
```
Assets/Scripts/Runtime/1.Domain/InGame/Skill/SkillDefinition.cs
  → namespace KillChord.Runtime.Domain.InGame.Skill
Assets/Scripts/Runtime/6.Composition/InGame/Player/PlayerInitializer.cs
  → namespace KillChord.Runtime.Composition.InGame.Player
```
- CG-041 クラス名のサフィックスは設計思想のクラス設計表に準拠し、実際の役割と 1 対 1 で一致させる。`*Composition` は具象クラス名に使わない（起動役は `*Bootstrap`、モジュール初期化は `*Initializer`、配線分割は `*Assembler`）。`Calculator` は `static class` 限定、`Controller` は `UseCase` / `Service` への委譲を行うクラスにだけ使い、状態機械の駆動・判定・記録などを行うクラスに付けない（例: 記録するクラスは `〇〇Recorder`）。複数画面・手順の調停は `*Coordinator`（不要な画面では作らない）とする。既存クラスの改名は対象モジュール改修時に段階的に適用し、新しく書くクラスから即時適用する

## その他

- CG-050 `using` ディレクティブはファイルの先頭にまとめて記述する
- CG-051 フィールド変数を公開する際はプロパティを使用する。変更を伴う場合は `public set` ではなく、`SetXxx` / `RecordXxx` のような意図が伝わるメソッドを介する。`Container` クラスにおいても `public set` を禁止し、コンストラクタ注入または内部 `Init` / 意図メソッドで確定させる
```csharp
public bool IsCompleted => _isCompleted;

public bool Complete()
{
    if (_isCompleted) { return false; }
    _isCompleted = true;
    return true;
}
```
- CG-052 アクセス修飾子は必ず明示的に記述する
- CG-053 マジックナンバーは排除し、代わりに定数で定義する
- CG-054 一行のブロックの場合でも以下のように、波カッコを使用する
{ Console.WriteLine("message"); }
- CG-055 1ファイルには1つの公開型（class / struct / interface / enum）のみを定義し、ファイル名を型名と一致させる。同じファイルに複数の型が要る場合は、片方をもう一方のプライベートなネスト型にする
- CG-056 `Partitura`（Symphony Framework 7.0.0、旧 ServiceLocator）から依存を取得するときは、必須の依存は `ServiceLookup.GetOrNull`、無くてもよい依存は `Partitura.TryGet` を使う（設計思想の DP-302 を参照）。`FindFirstObjectByType` 等による `Initializer` の手動探索・呼び出しを禁止する
- CG-057 `Partitura` からの取得と失敗時のログの定型が続く場合は、ヘルパーメソッドにまとめる
- CG-058 静的シングルトン（`static Instance`）を作らない。サービスはComposition層で生成して `Partitura` へ登録するか、必要な箇所へ注入する
- CG-059 Composition層の責務は「起動・生成・配線・破棄」に厳格限定する。UI Toolkit の `VisualElement` 操作・スタイル変更は `View`、画面進行・チュートリアル遷移は `Coordinator`、ステータス計算は `Calculator`（`static class`）、旧データ移行は `InfraStructure` の `Repository` へ分離する
- CG-060 1ファイルが400行、1メソッドが60行を超えたら、責務を分けて分割することを検討する
- CG-061 他のオブジェクトのメンバーを3段以上たどらない（`a.B.C.D` のような呼び出し）。必要な値は引数やメソッドで受け取る
- CG-062 値の変化を通知するときは、C# の event より R3 の ReactiveProperty を優先する。トゥイーンは手書きせず LitMotion を使う

## UnityAPI

- CG-070 データコンテナとして使用するScriptableObject（CreateAssetMenuが付く物）は
外部からのアクセスにはパラメータを読み取り専用にして
SerializeFieldのみで変更できるようにする
- CG-071 View層では `FindObjectsByType` / `FindFirstObjectByType` / `FindAnyObjectByType` でシーンを走査して依存を探さない。参照は `[SerializeField]` か、Composition層から渡す。Composition層で走査する場合も、取得に失敗したらログを出す
- CG-072 `Camera.main` を直接参照しない。カメラはカメラの所有者（CameraSystemView）から受け取る
- CG-073 シーンやプレハブに置くコンポーネント（MonoBehaviour の具象クラス）には `[AddComponentMenu("KillChord/<役割>/<機能>/<クラス名>")]` を付け、Add Component の一覧で役割ごとに並ぶようにする。コードから `AddComponent` するだけのもの、abstract クラスには付けない
  - 役割は置き場所で決める: `View`（4.View）、`Bootstrap` / `Initializer` / `LifecycleFactory` 等（6.Composition の役割別）、`Debug`（DebugWorld）、`Demo`（Demo）、`Rendering`（Shaders）
  - Composition 層のシーン配置コンポーネントは役割別に分類する（例: `[AddComponentMenu("KillChord/Bootstrap/<機能>/<クラス名>")]`、`[AddComponentMenu("KillChord/Initializer/<機能>/<クラス名>")]`）
  - 機能は、層・シーン区分（InGame / OutGame / Persistent）のフォルダを除いた最初のフォルダ名にする。機能のフォルダが無いときは、シーン区分の直下ならその名前、それ以外は `Common` にする
  - 最後の段はクラス名にする
  - CI（Component Menu Check）が付け忘れ・形の違いを警告する。`python KillChordConductor/Tools/component-menu/check_component_menu.py --fix` で付いていないものへ自動で付けられる
```csharp
[AddComponentMenu("KillChord/View/Enemy/EnemyView")]
public sealed class EnemyView : MonoBehaviour
```

## ログ出力

- CG-080 `Debug.LogError` / `Debug.LogWarning` は `[{nameof(ClassName)}] メッセージ` の形式で書き、MonoBehaviourの場合は第2引数に `this` を渡す
```csharp
Debug.LogError($"[{nameof(IngameComposition)}] バトルステージが選択されていません。", this);
```
- CG-081 この形式に従っていない古いログ（特に 5.InfraStructure と 4.View の一部）は、見つけても修正を必須としない。新しく書くログは必ず CG-080 の形式にする

## Notion に未記載の規則

Roslyn アナライザ（SKC0016）で検査している規則。Notion の「コード規定」へ追記するまで、ここに残す。

- `async void` は、Unityのイベント関数やイベントハンドラなど戻り値を `void` にしなければならない場合だけ使う。その場合は本体全体を `try`/`catch` で囲み、`OperationCanceledException` 以外の例外を `Debug.LogException` で出す。それ以外の非同期メソッドは `UniTask` / `UniTask<T>`（段階移行中の既存 API は `Task` / `Awaitable`）を返す
