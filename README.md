https://hibiki5201.github.io/SymphonyKillChord/home/

## セットアップ

### はじめて取るとき（役職に要るものだけ）

Unity プロジェクトを除いた軽い形で取り、そのあと要るものだけを選んで入れる。Git 2.35 以降が要る。

- Windows: PowerShell に次を貼る。取り終わると KillChord Conductor が開くので、「はじめの設定」で役職と入れるものを選ぶ。

  ```powershell
  irm https://raw.githubusercontent.com/HIBIKI5201/SymphonyKillChord/develop/KillChordConductor/Tools/Bootstrap/Get-SymphonyKillChord.ps1 | iex
  ```

- macOS / Linux: ターミナルに次を貼る。入れるものはその場で聞かれる。

  ```bash
  bash -c "$(curl -fsSL https://raw.githubusercontent.com/HIBIKI5201/SymphonyKillChord/develop/KillChordConductor/Tools/Bootstrap/Get-SymphonyKillChord.command)"
  ```

取り終わったフォルダは、GitHub Desktop・SourceTree・Fork などに「既存のリポジトリ」として足す（この形のリポジトリでの表示と操作は、まだ確かめていない）。Unity を使う人は、Unity を入れたあとに下の手順1・3・4を行う。もうクローンしてある PC では使わない（`KillChordConductor.exe` の「モジュール」で外せる）。

### すべてを取るとき（プログラマー・リードなど）

1. Unity Hub で `KillChordUnity/ProjectSettings/ProjectVersion.txt` のバージョン（Android Build Support 付き）を入れる。
2. リポジトリをクローンする。**フォルダ名は `SymphonyKillChord` のままにし、パスに日本語や空白を含めない。**（Unity と IDE はフォルダ名からソリューションを作るので、名前が違うと別名の `.slnx` ができる）
3. リポジトリ直下のセットアップをダブルクリックする。
   - Windows: `Setup.bat`（PowerShell からなら `./KillChordConductor/Tools/ProjectSetup/Setup-Project.ps1`）
   - macOS: `Setup.command`（Finder でダブルクリックするとターミナルで開く。ターミナルからなら `./Setup.command`）。Linux はターミナルから `./Setup.command`
   - サブモジュールの取得と git の設定（`submodule.recurse` / `core.longpaths`）を行い、Unity のバージョンと Android Build Support を確かめる。
   - Unity CLI（`unity` コマンド）が無ければ、公式のスクリプトで入れる。AI エージェントが Unity を操作するのに使う（エディタの操作はプロジェクトの `com.unity.pipeline` 経由）。
   - KillChord Conductor の「モジュール」で入れないと選んだものは取らない。Unity プロジェクトを入れていないときは、Unity の確認を飛ばす。
   - 直せない項目は、直し方を表示する。確認だけをするときは `Setup.bat -Check`（macOS / Linux は `./Setup.command -Check`）。
4. Unity Hub で `KillChordUnity` フォルダをプロジェクトとして追加して開く。セットアップが済んでいないと、起動時に「プロジェクトのセットアップ」ウィンドウが出る。

### 構成変更（2026-11-30）前のクローンを使っている場合

Unity プロジェクトはリポジトリのルートから `KillChordUnity/` へ移った。`git pull` のあと Unity を閉じて `Setup.bat`（macOS / Linux は `./Setup.command`）を1回実行すれば、移行が終わる。

- ルートに残った `Library` などのキャッシュ・`UserSettings`・Hot Reload などを `KillChordUnity/` へ移す（新しい場所に既にあるキャッシュは、古い方を消す）
- 古い場所のサブモジュールの作業フォルダを、新しい場所に取り出したものと突き合わせて消す。新しい側に無いファイル（Drive から取り込んだ素材など）は移し、中身が違うファイルは `Build/MigrationBackup/` へ退避する
- `Builds/` を `Build/` へ、ランナー本体を `KillChordUnity/BuildRunner/` へ移し、古い `Conductor/` などの生成物を消す
- 終わったら、Unity Hub に `KillChordUnity` フォルダを追加し直す

サブモジュールは次の3つで、どれも private リポジトリである（閲覧権限が必要。無ければリードに GitHub の招待を頼む）。必須は `KillChordUnity/Assets/AssetStoreTools` だけで、ほかは取得できなくてもセットアップは警告に留めて完了する（必須の一覧は `KillChordConductor/Tools/ProjectSetup/project-setup.json` の `RequiredSubmodules`）。

| パス | リポジトリ | 中身 | 必須 |
| --- | --- | --- | --- |
| `KillChordUnity/Assets/AssetStoreTools` | [SymphonyKillChord_AssetStoreTools](https://github.com/HIBIKI5201/SymphonyKillChord_AssetStoreTools) | 外部アセットと NuGet パッケージ。無いとコンパイルエラーになる | 必須（Unity を入れるとき） |
| `Docs/NotionSpecifications` | [SymphonyKillChord_Specifications](https://github.com/HIBIKI5201/SymphonyKillChord_Specifications) | Notion のプロジェクト ドキュメントの写し。CI が3時間ごとに更新する。仕様書ビューア・仕様検索で使う | 任意（警告） |
| `KillChordCRI` | [SymphonyKillChord_CriAtomCraft](https://github.com/HIBIKI5201/SymphonyKillChord_CriAtomCraft) | CRI Atom Craft のサウンドの元データ。サウンドを編集する人だけ使う | 任意（警告） |

セットアップの手順を増やしたら、`KillChordConductor/Tools/ProjectSetup/project-setup.json` の `SetupVersion` を上げる。既存のメンバーも、次に Unity を開いたときに再実行を促される。

## プロジェクト管理アプリ KillChord Conductor（Windows）

ルートの `KillChordConductor.exe` をダブルクリックすると、全役職の入口になる管理アプリが開く。ホームから Unity・CRI Atom Craft・Drive の素材・ドキュメント（Notion）を開け、プロジェクトの状態（ブランチ・未コミット・サブモジュール・Unity）と、直すべきことが並ぶ。初めて開くと「はじめの設定」が出て、役職と、この PC に入れるもの（Unity・サウンドの元データ・仕様の写し）を選べる。あとからは「モジュール」で出し入れする。役職を選ぶと、その役職がよく使う操作が前に並ぶ。スクリプト（初期化・ブランチの掃除・Android 端末へのインストール・ビルドランナーなど）は「すべての操作」にあり、`Ctrl+K` で言葉から探して動かせる。

アプリは自分では何も実行せず、同じフォルダの CLI `conductor.exe` を呼ぶ。操作ごとに同じことをするコマンドが出るので、PowerShell から直接打っても動く（`.\conductor.exe --help`）。画面は Windows の WebView2 で出す。管理者が要るスクリプトだけ、実行のときに UAC の確認が出る。新しい `.bat` / `.command` を足したら `KillChordConductor/launcher-scripts.json` にも登録する（詳しくは [KillChordConductor/README.md](KillChordConductor/README.md)）。

## Gemini CLI を使う

リポジトリのルートで `gemini` を実行する。Windows では `KillChordConductor/Tools/StartGemini.ps1` を実行すると、ルートへ移動してから起動する。macOS / Linux はターミナルでルートへ移動して `gemini` を実行する。
