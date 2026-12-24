# クラス設計

[設計思想](DesignPhilosophy.md) のクラス責務に関する正本（Notion「設計思想」の同期コピー）。対象レイヤーの節を読む。

準拠フレームワークは Symphony Framework 7.0.0（`Partitura` / `Manuscript` / `Attacca`）。

## 共通ルール（全レイヤー適用）

- **サフィックス厳守（`CG-041`）**: クラス名のサフィックスは、そのクラスの実際の責務と 1 対 1 で一致させる
- **`*Composition` クラス名の禁止**: `Composition` はレイヤー名・名前空間のみに使用し、具象クラス名のサフィックスとしては使用しない。役割別サフィックス（`Bootstrap` / `Initializer` / `Assembler` / `LifecycleFactory` / `Container` / `Debugger`）のいずれかを使用する
- **非同期型の統一**: 全レイヤー（Composition / Application / Adaptor / InfraStructure / View）を通じて、非同期処理は **`UniTask` / `UniTask<T>`** に統一する
- **イベント・状態通知の一本化**:
  - 同一モジュール内の変化通知: R3（`ReactiveProperty` / `Subject`）
  - モジュール間および Adaptor ↔ View 間の通知: Adaptor 層の `ISignal` + `DTO`
- **条件・判定ロジックの配置基準**:
  - 単一の `Entity` / `ValueObject` で完結する判定（`IsDead`、`CanUseSkill()`、`IsMaxLevel` 等）は自身のメソッド・プロパティに置く
  - 複数モデル・マスタにまたがる判定（ステージ解放可否、装備可否等）は `UseCase` / `Service` 内に記述し、複数箇所で再利用する純粋判定のみ `Calculator`（`static class`）へ切り出す
  - UI の表示切り替え条件（グレーアウト・バッジ表示等）は、業務的な可否（`bool CanClick` 等）を `Presenter` が `DTO` で渡し、見た目の切り替え自体は `View` 層で行う
- **既存クラスの移行方針**: 既存クラスの改名・構造解消は Phase 1（正本改定・新規コード即時適用）→ Phase 2（監査 P1 該当クラスの構造解消）→ Phase 3（対象モジュール改修時の段階的リネーム）の順で進める

## Domain層

### Entity（`*Entity` またはドメイン名）

Domain層にある値が可変な参照型オブジェクト。

型は `class`。識別子と状態を持ち、単体で完結する状態判定も持つ。

[実装例](DesignExamples.md#entity)は必要なときだけ参照する。

公開プロパティは読み取り専用にし、変更は `ChangeValue` のように意図が伝わるメソッド経由で行う。オートプロパティの `public set`、View/Infra 依存、`MonoBehaviour` 継承を禁止する（コード規定 `CG-051`）。

### ValueObject（VO）（`*Value` / `*Id` / `*Spec` 等）

Domain層にある値が不変な値型オブジェクト。

型は `readonly struct`。生成時の不変条件検証と単体判定を持つ。可変フィールドの保持と副作用のある処理を禁止する。

[実装例](DesignExamples.md#valueobject)は必要なときだけ参照する。

### Calculator（`*Calculator`）

Domain層にある、複数 Entity / ValueObject にまたがる純粋な計算および再利用される純粋判定（ダメージ、基礎ステータス補正、スコア算出等）を行うクラス。

型は **`static class` のみ**。インスタンス化、状態保持、外部 I/O、シーン・UI 参照を禁止する。

同じ引数には必ず同じ結果を返す。次の決まりを守る。

- 値の変わる `static` フィールドを持たない。`const` と `static readonly` の定数だけを持つ
- 乱数・現在時刻・補正値は、Application層が集めて引数で渡す。`UnityEngine.Random` や `Time.time` を中で読まない
- 計算に `UnityEngine.Mathf` を使わず、`System.Math` / `System.MathF` を使う
- 引数の中身を書き換えない。ログの出力や通知もしない
- 結果が複数あるときは、別のファイルに置いた `readonly struct` で返す

1つの `Entity` / `ValueObject` だけで決まる判定や変換は、Calculatorに出さず、自身のメソッドに置く。

## Application層

### UseCase / Service（`*UseCase` / `*Service`）

Application層にある、1 つのユースケースまたは複数 Entity を跨ぐ業務フローの調停を行うクラス。

型は `class`。複数モデル跨ぎの実行時条件チェックと実行手順を定義する。`MonoBehaviour` 継承、UI 要素・Audio・Prefab への直接アクセスを禁止する。

### Factory（`*Factory`）

Application層にあるApplicationとDomainのインスタンスを生成するクラス。

型は `class`。設定やリポジトリからの組み立てを行う。Factoryパターンを使用する。View 層オブジェクト（`GameObject` / `VisualElement`）の生成を禁止する。

### System / Runner（`*System` / `*Runner`）

Application層にある、毎フレームまたは定期 Tick で進行するランタイム処理を駆動するクラス。

型は `class`。タイマー、状態異常更新、判定更新等を担当する。`MonoBehaviour.Update()` の直接実装を禁止する（Tick は Composition 経由で注入する）。

### IRepository（`I*Repository`）

Repository の抽象インターフェース。

永続データ（セーブ・マスタ）の取得・保存ポートを定義する。具体的な保存先（`Manuscript`、`ScriptableObject`）の露出を禁止する。

### IGateway（`I*Gateway` / `I*Port`）

Application層にある、外部機能（CRIWARE、Steam/GPGS、シーン遷移 `Attacca` 等）を呼び出すための抽象ポート。

型は `interface`。プラットフォーム固有型・SDK 型の引数・戻り値露出を禁止する。

## Adaptor層

### Presenter（`*Presenter`）

Adaptor層にあるViewとDomainを仲介するクラス。

型は `class`。Query CommandのQueryを担当し、Domain / Application の状態を `DTO` に変換して `IViewModel` へ反映する。状態更新コマンドの実行、UI 要素の直接操作を禁止する。

### Controller（`*Controller`）

Adaptor層にあるDomainやApplicationの処理を実行するクラス。

型は `class`。Query CommandのCommandを担当し、View からの入力や `ISignal` を受けて Application の `UseCase` / `Service` へ委譲する。状態機械・記録処理・Query 処理の抱え込みを禁止する（`CG-041`）。

### Coordinator（`*Coordinator` / `*Flow`）

Adaptor層にある、複数 Controller / Presenter / 画面遷移・チュートリアル進行を跨ぐ進行調停を行うクラス。

型は `class`。単一画面で不要な場合は作成しない。`VisualElement` の操作・スタイル変更およびドメイン計算の直書きを禁止する。

### State（`*State`）

Adaptor層で保持する画面・セッション単位の一時状態（選択中 ID、タブ・ページ状態等）を持つクラス。

型は `class`。`public set` の公開（意図メソッド経由で更新する）および永続化の直接実行を禁止する。

### DataTransferObject（DTO）（`*Dto` / `*Data`）

Adaptor層にあるViewModelへ更新データを送るゼロアロケーションデータ転送オブジェクト。

型は `readonly ref struct`。参照の保持およびロジック実装を禁止する。

### Registry（`*Registry`）

Adaptor層にある、動的に生成・破棄されるDomainとView（または Presenter/Controller）の対応表を管理するクラス。

型は `class`。生成・破棄ロジックそのものの実装を禁止する（`LifecycleFactory` の責務）。

### IViewModel（`I*ViewModel`）

ViewModel（VM）の抽象インターフェース。

Presenter から View へ状態を渡す契約を定義する（`DTO` は `in` 修飾子で受け取る）。Unity UI 固有型の露出を禁止する。

### ISignal（`I*Signal`）

Signal の抽象インターフェース。

View や他モジュールからのイベント通知を受ける契約を定義する（`DTO` は `in` 修飾子で受け取る）。状態の保持を禁止する。

## View層

### View（`*View` / `*Panel` / `*Hud`）

View層にある UI 構築・`VisualElement` 操作・スタイル変更・描画・アニメーション（LitMotion）・入力受付と `ISignal` 発火を担うクラス。

型は `MonoBehaviour` / `class`。Domain / Application の直接参照およびゲームルール計算を禁止する。

### ViewModel（VM）（`*ViewModel`）

View層にあるUIに表示するデータを保持するクラス（`IViewModel` 実装）。

R3 `ReactiveProperty` で状態を保持し、Presenter から `in` 修飾子で `DTO` を受けて更新する。`UseCase` 実行および他モジュール `Partitura` 参照を禁止する。

### Signal（`*Signal`）

View層にあるイベントバス実装（`ISignal` 実装）。

`in` 修飾子で `DTO` を受け取り購読者へ通知する。状態保持および業務ロジックを禁止する。

### Spawner（`*Spawner`）

View層にあるViewのオブジェクト（Prefab / VFX / 3D モデル）の純粋な生成・プール返却を行うクラス。

型は `MonoBehaviour` / `class`。Factoryパターンを使用する。Domain Entity の生成および DI 配線を禁止する（複数層横断なら `LifecycleFactory` を使用する）。

### Config（`*Config`）

View層にある、View専用の見た目・演出パラメータ（色、演出時間、オフセット等）を格納するクラス。

`ScriptableObject` で実装する。Viewのみで完結する設定データがある場合に使用し、ゲームバランス・ドメイン仕様値の混在を禁止する（ドメインロジックに関連する場合は **Asset** を使用する）。

## InfraStructure層

### Asset（`*Asset` / `*AssetBase`）

InfraStructure層にある、外部データや多態的設定アセットを定義する `ScriptableObject` クラス。

Domain層などに対となるクラスが存在し、それのパラメータを導入できるようにする。ランタイム状態の保持を禁止する。

種類が増えていくデータ（判定条件、演出など）は、抽象基底クラス（`XxxAssetBase`）を用意し、`[SerializeReference, SubclassSelector]` を付けたフィールド（配列 / List）でインスペクタから多態的に選択できるようにする。基底クラスは `abstract Create()` を持ち、対応するDomain層の型へ変換する。こうすると、新しい種類を足したときにインスペクタの選択肢が自動で増え、他のコードを変えずに済む。

### Repository（`*Repository`）

InfraStructure層に実装があり、Application層に抽象があるクラス（`IRepository` 実装）。

`Manuscript`、マスタアセット、ローカルストレージとの読み書きおよび旧データ ID マイグレーション実装を担当する。旧データの移行は起動時に1回だけ行い、値を取得するたびには行わない。業務ルール判定および UI 通知を禁止する。

### Gateway（`*Gateway` / `*Bridge`）

InfraStructure層にある、CRIWARE、Steam/GPGS、`Attacca` などの外部 SDK・フレームワーク接続実装（`IGateway` 実装）。

シーン初期化順序の制御を禁止する。

## **Composition層**

Composition層の責務は **「起動・生成・配線・破棄」に厳格限定** する（`CG-059`）。

### Bootstrap（`*Bootstrap` / `*EntryPoint`）

Composition層にある、シーンまたは永続スコープの起動エントリーポイント。

型は `MonoBehaviour`。`InitializationCoordinator<TModule>` を駆動し、`Initializer` 群の実行順序と `Shutdown()` を統括する。個別モジュールの DI 配線、ゲームロジック、UI 制御を禁止する。

### Initializer（`*Initializer`）

Composition層にある初期化やDIを実行するクラス。

`InGameInitializationModuleBase` / `OutGameInitializationModuleBase` / `PersistentInitializationModuleBase` のいずれかを継承し、`Init()` → `ResourceLoadAsync(CancellationToken)` → `Build()` → `Ready()` の順で呼ばれるライフサイクルを実装する。`ModuleName` と `Order`（実行順）を持ち、`InitializationCoordinator<TModule>` が `Order` の昇順で全モジュールをフェーズごとに実行する。いずれかのフェーズが失敗した場合、以降のフェーズは実行されない。

同じ `Order` のモジュールがあってもよい。ただし、同じ `Order` のモジュールの実行順は保証されない。順序に依存するものは `Order` を分ける。

シーン終了時は `Shutdown()` を登録順の逆順で呼び出す。1つのモジュールの `Shutdown()` が例外を出しても、残りのモジュールの破棄を続ける。

`MonoBehaviour` 直接継承による手動呼び出し、`VisualElement` 操作、毎フレーム `Update()` での業務処理を禁止する。

### Assembler（`*Assembler`）

Composition層にある、特定サブシステム（入力、設定、アニメーション等）の純粋な組み立て・結線ユニット。

型は純粋 C# の `class`。`Initializer` や `LifecycleFactory` から呼ばれて `Build()` / `Dispose()` を行う（肥大化防止の分割単位）。`Partitura` への無秩序な直接アクセスおよびライフサイクル自己起動を禁止する。

### LifecycleFactory（`*LifecycleFactory`）

Composition層にある、ランタイム中に動的に生成・破棄されるオブジェクト群（敵、ボス、弾等）の複数レイヤー横断の生成・配線・`Registry` 登録・破棄を行うクラス。

型は `class` / `MonoBehaviour`。NavMesh 制御、マテリアル演出、登場・死亡シーケンス等のランタイム挙動の抱え込みを禁止する（View / System へ分離する）。

### Container（`*ModuleContainer` / `*Container`）

Composition層にある、`Partitura.Register` で登録し `Partitura.TryGet<T>()` / `ServiceLookup.GetOrNull` で取得される**読み取り専用の依存公開コンテナ**。

他モジュールへ公開してよい Adaptor / Application 契約のみを公開する。そのモジュールが動くのに必須の依存は `ServiceLookup.GetOrNull`、無くても動く依存は `Partitura.TryGet<T>()` で取得する。

`public set` の公開（`CG-051`）、`Initializer` や内部実装クラスの露出（循環依存の原因）を禁止する。

### Debugger（`*Debugger`）

Composition層にあるデバッグ表示・検証用フックのクラス（`Develop` / `Editor` 環境限定）。

`Runtime` アセンブリには置かず、`Develop` アセンブリの `Assets/Scripts/DebugWorld/Develop/Composition/` または `Editor` へ隔離する（例: `SkillBuildDebugger`）。`Runtime` アセンブリへの配置および `using UnityEditor` の無条件混入を禁止する。

### 非同期処理の型

全レイヤー（Composition / Application / Adaptor / InfraStructure / View）を通じて、非同期処理は **`UniTask` / `UniTask<T>`** に統一する。

既存の `IInitializationModule.ResourceLoadAsync` 等における `Awaitable<bool>` や `Task<T>` / `ValueTask<T>` は、段階的に `UniTask` / `UniTask<T>` へ移行する。

非同期メソッドは `CancellationToken` を引数で受け取り、読み込みやループの末端まで渡す。

## 開発環境の置き場所

- `Runtime`: `Assets/Scripts/Runtime/`
- `Develop`: `Assets/Scripts/DebugWorld/Develop/`（アセンブリ `KillChord.Develop`）
- `Editor`: `Assets/Editor/Scripts/`（アセンブリ `KillChord.Editor`）
- `DevelopProducts`: `Assets/DevelopProducts/`
- `Demo`: `Assets/Scripts/Demo/`（アセンブリ `KillChord.Demo`）。体験版のタイマー・強制出撃・終了演出など。定義シンボル `KILLCHORD_DEMO` があるときだけコンパイルされる
