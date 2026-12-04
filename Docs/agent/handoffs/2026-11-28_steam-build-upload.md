# Steam へビルドを上げてビルド審査に出す手順

Steam 版（AppID 5766870）のビルドを CI でアップロードし、Valve のビルド審査に出すまでの手順と、2026-11-28 時点の状況をまとめる。

## 2026-12-05 時点の状況

| 項目 | 状態 |
| --- | --- |
| ストアページ | 2026-12-05（日本時間）に「近日登場」として公開済み |
| 予定リリース日 | 2027-01-29（仮）。ストアの表示は「近日登場」 |
| デポ | 5766871「Symphony Kill Chord Content」。4 つのパッケージから参照済み。`.github/steam/app_build.vdf` と一致 |
| インストールフォルダ | `Symphony Kill Chord` |
| 起動オプション | `Symphony Kill Chord.exe`、Windows、64 ビットのみ（Steamworks で公開済み） |
| 再頒布可能コンポーネント | 「不要」にチェック（Unity の Windows プレイヤーは VC++ ランタイムを同梱しないで動くため） |
| Steamworks SDK | Steamworks.NET を組み込み済み（#2888 で develop にマージ済み） |
| アップロード用 CI | `.github/workflows/SteamUpload.yml`（develop にマージ済み） |
| アップロード用アカウント | 作成済み。steamcmd のログインと、Environment「Steam」の Secrets 2 件の登録まで済み（2026-12-05、`gh secret list` で確認） |
| Release ビルド | 2026-12-05 に develop から Release の Master（Windows）を CI で開始した。終わったら手順 5 へ進む |

exe 名は AutoBuilder が `Application.productName + ".exe"` で決める（`KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs`）。productName を変えたら、Steamworks の起動オプションも直す。

## ビルド審査までの手順

手順 1・3・4 は 2026-12-05 までに済んだ。

### 1. #2888 を develop に入れてコンパイルを確認する（ヒビキさん）

develop Draft #2888 をマージし、PC の本体クローンでまとめてコンパイルを確認する。Steamworks.NET は UPM の git URL で入るため、初回は packages-lock.json が更新される。その差分もコミットする。

### 2. Steam 連携入りの Release ビルドを作る

`Release_Master_Windows` / `Release_Dev_Windows` のビルドプロファイルにだけ `KILLCHORD_STEAM` が入っている。Demo・展示用は Steam に接続しない。

`BuildAndRelease.yml` で Release の Master ビルドを作り、GitHub Releases に `master-release-windows-vX.Y.Z.zip` が出ることを確認する。ZIP の中に `steam_api64.dll` があれば、Steam 連携が入っている。

### 3. アップロード用の Steam アカウントを用意する（ヒビキさん）

1. ビルドのアップロード専用の Steam アカウントを新しく作る。普段使いのアカウントは使わない。
2. Steamworks の「ユーザーと権限」→ 該当グループ（Sinfonia Studio）にそのアカウントを招待する。
3. アプリ 5766870 に対して、「アプリのメタデータを編集」と「アプリの変更を Steam に公開」の権限だけを付ける。財務や、ユーザー管理の権限は付けない。

### 4. config.vdf を作って GitHub に登録する（ヒビキさん）

CI の runner では Steam Guard のコードを入力できない。そのため、ログイン済みの状態のファイル（config.vdf）を Secret に入れる。

1. PC で steamcmd を入れて、アップロード用アカウントで一度ログインする（Steam Guard のコードを入力する）。

   ```powershell
   cd C:\steamcmd
   .\steamcmd.exe +login <アップロード用アカウント名> +quit
   ```

2. ログイン後にできる `C:\steamcmd\config\config.vdf` を base64 にする。

   ```powershell
   [Convert]::ToBase64String([IO.File]::ReadAllBytes("C:\steamcmd\config\config.vdf")) | Set-Clipboard
   ```

3. GitHub のリポジトリ設定 → Environments で、`Steam` という Environment を作る。
4. その Environment に Secrets を 2 つ登録する。
   - `STEAM_USERNAME`：アップロード用アカウント名
   - `STEAM_CONFIG_VDF`：2 でコピーした base64 文字列
5. Environment の「Required reviewers」にヒビキさんを入れると、アップロード前に毎回承認を求められる（任意）。

config.vdf は、パスワードの代わりになる認証情報。ファイルやコピーした文字列を、チャット・Issue・Notion に貼らない。失効したら 1 からやり直す。

### 5. CI でアップロードする

GitHub Actions の「[CI/CD] Steam Upload」を手動で実行する。

- `release_tag`：2 で作ったリリースのタグ（例：`master-release-v3.2.0`）
- `steam_branch`：最初は `none`

`none` だと、アップロードしたビルドはどのブランチにも反映されない。

### 6. default ブランチに反映する（ヒビキさん）

Steamworks →「SteamPipe」→「ビルド」で、上げたビルドを default ブランチに設定し、「変更を公開」で公開する。未リリースのアプリでは、所有者（開発者パッケージ）しかダウンロードできない。

### 7. Steam から起動して 5 分遊ぶ（ヒビキさん）

ビルドのチェックリストに「Steam で 5 分間プレイ済み」がある。Steam クライアントのライブラリからインストール・起動し、5 分以上遊ぶ。あわせて、次の 2 点を確かめる。

- Steam オーバーレイ（Shift+Tab）が開くこと（Steamworks.NET の初期化が成功している証拠）
- Steam を経由せずに exe を直接起動したとき、Steam 経由で再起動されること（Release の Master ビルドのみ）

### 8. 予告編を上げる

ビルドのチェックリストには「ゲームプレイ予告編がストアに公開されている」もある。ストアページの「予告編」タブに、ゲームプレイの動画を上げる（1920×1080、30fps 以上推奨）。動画はまだ用意されていない。

### 9. ビルド審査に出す（ヒビキさん）

アプリのランディングページ（`https://partner.steamgames.com/apps/landing/5766870`）で、ビルドのチェックリストが全部そろったら審査に出す。審査は最大 14 営業日かかる。

## リリースまでの条件（Steam 側）

- ストアページとビルドの両方が審査を通っていること
- 「近日登場」で 2 週間以上公開していること
- アプリクレジットを買ってから 21 日以上たっていること（満たしているかは Steamworks の表示で確かめる）

予定日の 2027-01-29 は仮の値。ビルド審査の進み具合で決め直す。
