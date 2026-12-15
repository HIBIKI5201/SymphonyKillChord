---
name: skc-unity-dialogs
description: "Unity Editorのモーダルダイアログで止まったとき（EDITOR_BLOCKED_BY_DIALOG、起動・ビルド・recompileが進まない）に、Unity CLIで内容を確かめてボタンを押す、または次回から止まらない起動オプションを選ぶ。"
---

# Unity ダイアログ対応

[AGENTS.md](../../../AGENTS.md) を優先する。Unity CLI 1.0（beta.16以降）と、ダイアログ通知に対応した Editor（Unity 6.7 / 7.0 以降の対応ビルド）が前提。プロジェクトは `--project-path KillChordUnity` を付ける。

## 1. 止まっているダイアログを確かめる

```
unity status
unity command editor dialog
```

- `unity status` でダイアログ待ちかが分かる。`unity command editor dialog` で表示中のダイアログの `<id>`・メッセージ・ボタン一覧を取る。
- ダイアログでメインスレッドが止まっていても、対応 Editor は専用のエンドポイントで CLI に応答する。GUI がなくても進められる。

## 2. ボタンを押して続ける

```
unity command editor dialog answer <id> <button>
```

- `<button>` は表示されたボタンのラベル（大文字・小文字は区別しない）。
- 押してよいのは、作業を続けるだけで何も失わないボタン（例: Packages with Errors の `Dismiss`、情報表示の `OK`）。ユーザーに閉じてもらうよう頼む前に、まずこれを試す。
- **破壊的なボタンはユーザーの許可を得てから押す**: 変更を破棄する（`Don't Save`・`Discard`・`Revert`）、上書き・削除する、Safe Mode を抜けて続行する、アップグレード・API Updater を承認する、など。メッセージとボタン一覧をそのまま伝えて確認する。未保存の Scene・Prefab の扱いは AGENTS.md の preflight の規則と同じ。
- 押したボタンと理由は報告に書く。

## 3. コマンドが通らないとき

古い Editor やサードパーティ製プラグインの独自ダイアログでは `unity command editor dialog` が応答しない。GUI のない環境ではそのプロセスを続けられないので、ユーザーに伝えたうえでプロセスを終了し、下の起動オプションを見直す。GUI のある PC なら、ユーザーに閉じてもらう。

## 4. 次回から止まらないようにする

| 目的 | コマンド |
| --- | --- |
| アップグレード・API Updater を自動承認する（バッチモード） | `unity open --batchmode --accept-upgrades` |
| ダイアログで無限待ちせず即エラーで抜ける（Safe Mode・アップグレード確認などを検知し、ダイアログ名を出力） | `unity open --until-ready` |
| 利用規約ダイアログを事前に承諾する（CI・コンテナ向け） | `unity terms accept <version>` |

- `--accept-upgrades` は承認を伴うので、ユーザーが頼んだとき・CI の定型処理だけで使う。
- Editor 起動引数 `-automated` でもモーダル全般を抑止できるが、**シーンに未保存の変更がある状態で終了しようとすると、保存確認ダイアログが抑止されたままデッドロックする**ケースが報告されている。`-automated` で動かすときは、終了前に必ず明示的に保存か破棄をする（破棄はユーザーの許可を得る）。
