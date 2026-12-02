# RC 固定・展示用コピー・署名済み Android ビルド確認手順（2026-12-02）

対象 Issue: `#2418`（P2, P4, P7）、`#2362`（P8）、`#2415`（P1）

---

## 1. RC 版番号体系と `versionCode` 設計（2026-12-02 確定）
- 現在のリポジトリ版タグが `v4.1.0` まで進んでいるため、RC タグは現行体系に合わせた **`vX.Y.Z-rc.N`**（例: `v4.2.0-rc.1`, `v4.2.0-rc.2`）を使用する（`TagBuildVersion.yml` の自動連番 `vX.Y.Z` とは干渉しない）。
- `BuildVersionSettings.cs` の算出式:
  - `versionCode = major * 10_000_000 + minor * 100_000 + patch * 100 + releaseSlot`
  - `releaseSlot`: RC 版は `rcNumber`（`1..98`）、正式版は `99`。
  - 例: `4.2.0-rc.1` (`40200001`) < `4.2.0-rc.2` (`40200002`) < `4.2.0` (`40200099`) < `4.2.1-rc.1` (`40200101`) となり、Google Play の単調増加要件と既版 `4001000`（`4.1.0`）との前方互換を満たす。

---

## 2. 候補タグ（RC）の固定とビルド手順
1. **RC タグの発行**:
   - GitHub Actions の `[Release] Create RC Tag`（`.github/workflows/CreateReleaseCandidate.yml`）を手動実行し、`version`（例: `v4.2.0-rc.1`）、`ref`（対象ブランチ/SHA）、`platforms`（`Windows,Android`）、`note` を指定する。
   - ワークフローが本体 SHA、`KillChordUnity/Assets/AssetStoreTools` サブモジュール SHA、`ProjectVersion.txt` の Unity 版、`packages-lock.json` の SHA-256 を記録した注釈付きタグを作成する。
2. **ビルド入力の固定確認**:
   - 外部 Drive ZIP を使う期間中は、`AutoBuildAndRelease` 変数の `GDRIVE_ASSET_EXPECTED_SHA256` に採用 ZIP の SHA-256 を設定し、同一入力を強制する。
   - サブモジュール正本のみで完結できる状態が確認できたら、`SKIP_GDRIVE_ASSET_ZIP = true` へ切り替える。
   - `Master` ビルドでは `ASSET_STORE_TOOLS_DEPLOY_KEY` が必須となる。
3. **候補ビルド実行（`BuildAndRelease.yml`）**:
   - RC タグを打ったコミットまたは対象ブランチから手動実行（`build_mode=Master`, `build_variant=release` または `exhibition`）する。
   - RC ビルドまたは一部プロファイル失敗時は自動的に `prerelease: true` / `make_latest: false` となる。
   - 生成された GitHub Release 本文の「ビルド入力」節と、Artifact `build-manifest-*`・`build-layout-*` を確認する。

---

## 3. 展示用コピーの固定運用（#2418 P4）
- 展示会・試遊台へ配布するビルドは、必ず `exhibition` バリアント（`Exhibition_Master_Windows` / `Exhibition_Master_Android`）または承認済み RC タグの成果物から作成し、ローカルの手動ビルドを混ぜない。
- Drive の `06_Build`（展示コピー置き場）へ配置する際は、以下のメタデータを台帳（Notion / 配布メモ）へ必ず残す:
  - 元 RC タグ（例: `v4.2.0-rc.1`）とリリースタグ（例: `master-exhibition-v4.2.0-rc.1`）
  - 本体コミット SHA・`AssetStoreTools` サブモジュール SHA
  - 配置 ZIP ファイル名・SHA-256 ハッシュ
  - 承認日・承認者・試遊台実機での起動確認結果

---

## 4. 署名済み `Release_Master_Android` 確認チェックリスト（#2418 P2）
1. **事前（初回のみ・ユーザー作業）**:
   - ディレクター PC にある本番アップロード鍵（`.jks`）とパスワード・エイリアスを GitHub Environment `AutoBuildAndRelease` の Secrets（`ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`）へ登録し、鍵ファイルのオフラインバックアップを取る。
2. **CI 事後検証の確認**:
   - `BuildAndRelease.yml` の `Android 成果物の署名・版番号事後検証` ステップで `jar-verified` かつ `CN=Android Debug` でないこと（アップロード鍵の SHA-256 指紋一致）を確認する。
3. **Play Console クローズドテストでの版更新確認**:
   - 1 本目（例: `v4.2.0-rc.1` の AAB）をクローズドテストトラックへアップロードし、署名エラー・パッケージ名・Target SDK（36）エラーが無いことを確認する。
   - 2 本目（例: `v4.2.0-rc.2` または `v4.2.0`）を続けてアップロードし、`versionCode` 増加により正常に更新受付されることを確認して完了とする。
