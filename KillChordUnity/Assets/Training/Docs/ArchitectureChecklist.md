# セルフレビュー用アーキテクチャチェックリスト

提出前に以下を自己確認する。正本は [DesignPhilosophy.md](../../Scripts/DesignPhilosophy.md) / [CodeGuidelines.md](../../Scripts/CodeGuidelines.md)。

## 6レイヤー構成（DesignPhilosophy.md）

- [ ] Domain はピュアクラスで、他レイヤーを参照していない
- [ ] Application はピュアクラスで、Domain のみ参照している
- [ ] Adaptor はピュアクラスで、Domain / Application のみ参照している
- [ ] View は Adaptor のみ参照し、Domain / Application に直接アクセスしていない
- [ ] InfraStructure は Domain / Application / View を参照してよいが、Adaptor を参照していない
- [ ] Composition は依存をつなぐことに専念し（CG-059）、業務ロジックや UI レイアウト計算を持っていない
- [ ] 下層が上層を参照したい場合はインターフェースを自層に定義し、下層が実装、Composition が DI 注入している

## 命名・コメント規約（CodeGuidelines.md）

- [ ] 名前空間はレイヤーフォルダの番号を除いた構成と一致している（CG-040）
- [ ] クラス名のサフィックスが実際の役割と一致している。`Controller` は UseCase への委譲のみ（CG-041）
- [ ] フィールドは `_camelCase`、クラス/プロパティ/メソッドは `PascalCase`、引数は `camelCase`（CG-030〜032）
- [ ] 定数は `UPPER_SNAKE_CASE`（CG-033）
- [ ] イベントは `On` 接頭辞、ハンドラは `Handle` 接頭辞 / `Handler` 接尾辞（CG-034, CG-035）
- [ ] インターフェースは `I` 接頭辞、メソッドは動詞始まり、bool プロパティは `Is`/`Has` 接頭辞（CG-036〜038）
- [ ] すべてのメソッド・公開プロパティ・イベント・クラスにサマリーを付けている（CG-020〜023, CG-028）

## その他規約

- [ ] フィールド公開はプロパティ経由。変更は `public set` ではなく意図が伝わるメソッド（CG-051）
- [ ] マジックナンバーを定数化している（CG-053）
- [ ] 1ファイル1公開型、ファイル名と型名が一致している（CG-055）
- [ ] 静的シングルトン（`static Instance`）を作っていない（CG-058）
- [ ] 値の変化通知は `event` より R3 の `ReactiveProperty` を優先している（CG-062）
- [ ] ScriptableObject はパラメータ読み取り専用、`[SerializeField]` のみ変更可（CG-070）
- [ ] View でシーン走査（`FindObjectsByType` 等）を使っていない（CG-071）
- [ ] 具象 MonoBehaviour に `[AddComponentMenu("KillChord/<役割>/<機能>/<クラス名>")]` を付けている（CG-073）
- [ ] ログは `[{nameof(ClassName)}] メッセージ` 形式（CG-080）

## 研修隔離（本計画書固有）

- [ ] `Assets/Training/` から本番コード・本番アセットを参照していない
- [ ] `Assets/Training/` 配下に `Resources/` フォルダを作っていない
- [ ] 研修シーンを Build Settings に登録していない
- [ ] Runtime 研修 `.asmdef` が `autoReferenced: false` かつ `defineConstraints: ["UNITY_EDITOR"]` になっている
