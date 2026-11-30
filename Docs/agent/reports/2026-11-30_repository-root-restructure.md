# リポジトリ構成をルート統括型に変える（調査と移行計画）

- 作成: 2026-11-30 / 対象: HIBIKI5201/SymphonyKillChord（develop 992ffbcf 時点）
- 状態: **実装済み**（ブランチ `feature/tools/repo-root-restructure/agent`）。PC の本クローンでの移行と Unity のコンパイル確認は未実施。
- 版: develop へのマージでマイナーを上げる（develop 向け PR にラベル `version:minor`。TagBuildVersion.yml の仕組み）。
- 3章の調査は提案時（移動前）のパスで書いている。決定は2章・4章が正。

## 1. 目的

今はリポジトリのルート＝Unityプロジェクト。これをやめ、ルートを「開発全体の入口」にして、Unity・CRI・ビルド・SinfoniaOperator・KillChordConductor を並べる。KillChordConductor が全体を統括する（Unity を開く・CRI を開く・ビルド・初期化・仕様書）。

## 2. 移行後のツリー（決定）

ユーザーの決定（2026-11-30）: フォルダ名には KillChord を付ける（空白なし）。BuildRunner は Unity 側で git 管理、`Build/` は Unity のビルド成果物だけで git 管理外。RoslynAnalyzers は Unity 側。ソリューションはルートにも出す。HomePage はルート。`scripts/` は `KillChordConductor/Tools/` へ。コンポーネントに属するスクリプトはそのフォルダに置く。

```
SymphonyKillChord/                 … リポジトリのルート（開発全体の入口）
├─ KillChordConductor.exe / conductor.exe   … 入口（GUI / CLI）
├─ Setup.bat / Setup.command       … 初期化の入口（中身は KillChordConductor/Tools/ProjectSetup）
├─ SymphonyKillChord.sln(x)        … 生成物。Unity が書き出したものに SinfoniaOperator・アナライザを足してルートにも出す
├─ README.md / AGENTS.md / CLAUDE.md / third-party-notices.md / HomePage/ / spec/ / Docs/
├─ .github/ .agents/ .claude/ .codex/ .gemini/ .anatomia/ .augur/ .editorconfig .coderabbit.yaml .mcp.json
├─ KillChordUnity/                 … Unity プロジェクト（旧ルート）
│  ├─ Assets/（AssetStoreTools はサブモジュール）Packages/ ProjectSettings/ UIElementsSchema/
│  ├─ BuildRunner/                 … 自前ランナー（旧ルート BuildRunner/）
│  ├─ RoslynAnalyzers/             … 旧ルート RoslynAnalyzers/
│  ├─ .vsconfig .vscode/ .uloop/ .utmp steam_appid.txt
│  └─ （生成物: Library/ Temp/ Logs/ UserSettings/ obj/ *.csproj *.sln）
├─ KillChordCRI/                   … CRI Atom Craft（サブモジュール。旧 Sound/CRIAtomCraft）
├─ Build/                          … Unity のビルド成果物だけ（git 管理外。旧 Builds/）
├─ SinfoniaOperator/               … そのまま
└─ KillChordConductor/             … 旧 Conductor/
   └─ Tools/                       … 旧 scripts/*・PowerShell/ProjectSetup・StartGemini.ps1・Clean-Branches.*・GitHub-Collaborators.*
```

`.gitmodules` のサブモジュール名は旧名のまま（パスだけ変更）。PC の `.git/modules/<名前>` をそのまま使える。

## 3. 現在の構成に依存しているもの（網羅調査）

調べ方: ルートの git 管理ファイル全体（Assets/AssetStoreTools・仕様書の写しを除く）を `rg` で、`Assets/` `Packages/` `ProjectSettings/` `Library/` `UserSettings/` `Builds` `Sound/CRIAtomCraft` `Docs/NotionSpecifications` `Setup.bat` `--project-path` `GetParent(Application.dataPath)` などで検索。ヒットしたファイルを用途ごとに分類した。

### 3.1 Git の設定
| ファイル | 依存 | 直し方 |
| --- | --- | --- |
| `.gitmodules` | `Assets/AssetStoreTools`、`Sound/CRIAtomCraft` | `git mv` で `Unity/Assets/AssetStoreTools`、`CRI` に。`Docs/NotionSpecifications` は据え置き |
| `.gitignore` | `/Library/` `/Temp/` `/Logs/` `/UserSettings/` `/Assets/...` などルート固定（先頭 `/`）。**`/[Bb]uild/` があり、新しい `Build/` が無視される** | Unity 用の行を `/Unity/` 起点に書き換え、`/[Bb]uild/` を外して `/Build/Output/` を足す。`Packages/com.singularitygroup.hotreload/` `Assets/SceneDependencyCache/` も同様 |
| `.gitattributes` | 依存なし（拡張子だけ） | 変更なし |
| LFS | 使っていない | なし |

### 3.2 GitHub Actions（`.github/`）
| ファイル | 依存 | 直し方 |
| --- | --- | --- |
| `BuildAndRelease.yml`（約80箇所） | トリガー `paths: Assets/** Packages/** ProjectSettings/**`、`UNITY_PROJECT_PATH=$Workspace`、`Library` の容量判定・`git clean -e Library/`、`ProjectSettings/KillChord/AutoBuilderSettings.asset`、`ProjectSettings/ProjectVersion.txt`、`Assets/Plugins/Android/gradleTemplate.properties`、AssetStoreTools の取得先 `path: Assets/AssetStoreTools`、成果物 `Builds/` | すべて `Unity/` 起点に。`UNITY_PROJECT_PATH=$Workspace\Unity`。成果物は `Build/Output/` |
| `TagBuildVersion.yml` | `paths: Assets/** Packages/** ProjectSettings/**` | `Unity/**` に。**直さないと移行後は版タグが一切付かない** |
| `SteamUpload.yml` + `.github/steam/app_build.vdf` | 成果物の場所（CONTENT_ROOT） | `Build/Output/` に合わせる |
| `UnityEditModeTests.yml` / `ValidateUnityEditMode.yml` | GameCI に `projectPath` 未指定（＝ルート）、`Library` キャッシュ、`hashFiles('Packages/...','ProjectSettings/...','Assets/**/*.asmdef')`、`git rev-parse HEAD:Assets/AssetStoreTools`、変更判定の正規表現 `^Packages/` など、`nugetforunity restore "$GITHUB_WORKSPACE"` | `projectPath: Unity`、キャッシュパス・ハッシュ・正規表現を `Unity/` に |
| `ComponentMenuCheck.yml` `DemoMasterDiff.yml` `RoslynAnalyzers.yml` `AgentHarness.yml` | `paths:` に `Assets/...` | `Unity/Assets/...` に |
| `Conductor.yml` | `paths: Conductor/**`、ビルド・exe の場所 | `KillChordConductor/**` に |
| `DeploySinfoniaOperator.yml` `NotionSpecificationsSync.yml` `HomePageDeploy.yml` `SinfoniaOperator.yml` | SinfoniaOperator・Docs・HomePage は動かさない | 変更なし（HomePage はクレジットの参照だけ 3.6） |
| `.github/scripts/RestoreTrackedUiAssets.ps1` | `Assets/**/*.uxml` などの glob | `Unity/Assets/**` に |
| `.github/PULL_REQUEST_TEMPLATE/non-unity.md` | 「Assets を触らない」旨の記述 | 文言を `Unity/` に |
| `AutoCreate*.yml` `Validate*PR*.yml` `CleanupStaleBranches.yml` | パス依存なし | 変更なし |
| **自前ランナー（PC）** | 作業フォルダの `Library`（数十GB）がルート直下にある | 移行時に `Unity\Library` へ移す（4章）。移さないと初回ビルドで Library を作り直し（約1時間） |

### 3.3 初期化・セットアップ
| ファイル | 依存 | 直し方 |
| --- | --- | --- |
| `Setup.bat` / `Setup.command` | `PowerShell\ProjectSetup\Setup-Project.ps1` を呼ぶ | 呼び先を新しい場所に |
| `PowerShell/ProjectSetup/Setup-Project.ps1` `.sh` | `ProjectSettings\ProjectVersion.txt`、`UserSettings\KillChord\ProjectSetupState.json`（ルート基準） | `Unity\` 起点に。移行用の手順（4章）もここに入れる |
| `PowerShell/ProjectSetup/project-setup.json` | `RequiredSubmodules: ["Assets/AssetStoreTools"]` | `Unity/Assets/AssetStoreTools` |
| `Assets/Editor/ProjectSetup/ProjectSetupChecker.cs` / `ProjectSetupWindow.cs` | `GetParent(Application.dataPath)` をリポジトリのルートとして `.gitmodules`・`PowerShell/ProjectSetup/project-setup.json`・`Setup.bat` を探す | ルートを「Unityプロジェクトの1つ上」にする共通ヘルパー（`RepositoryPaths`）を作って使う |
| `Builds\Install_App.ps1`（PCだけのファイル、git 管理外） | `Builds\` の中 | `Build\Output\` へ移す。中のパスはPCで確認 |

### 3.4 KillChordConductor（旧 Conductor）
| ファイル | 依存 | 直し方 |
| --- | --- | --- |
| `Conductor/src/cli/Commands.cpp` | `Root/ProjectSettings/ProjectVersion.txt`、`-projectPath <root>`、`Sound/CRIAtomCraft`、`Docs/NotionSpecifications`、サブモジュールの判定 | Unity の場所を `Root/Unity`、CRI を `Root/CRI` に。定数を1箇所に集める |
| `Conductor/src/core/ProjectStatus.*` `RepositoryRoot.*` | `.git` からルートを探す（ルートは変わらないので可） | 表示文言だけ |
| `Conductor/home.json` `launcher-scripts.json` | `Sound/CRIAtomCraft`、`Builds\Install_App.ps1` など | 新パスに |
| `Conductor/ui/app.js` `dev-mock.js` / `tests/CoreTests.cpp` | 上記パスの文字列 | 新パスに |
| `Conductor/CMakeLists.txt` / ルートの `conductor.exe` `KillChordConductor.exe` | exe の出力先＝ルート | フォルダ名変更に合わせる（exe はルートに残す） |
| `scripts/conductor/test_check_launcher_scripts.py` | `.bat`/`.command` と `launcher-scripts.json` の対応 | 新パスに |

### 3.5 Unity エディタ拡張（Assets/Editor）でリポジトリのルートを前提にしているもの
`Directory.GetParent(Application.dataPath)` は移行後「Unity/」を指すので、リポジトリのルートにあるものを読むコードはすべて直す。
| ファイル | 読むもの |
| --- | --- |
| `Scripts/SinfoniaOperator/NotionSpecificationsAutoPull.cs`、`Scripts/SpecViewer/SpecMirror.cs` `SpecViewerWindow.cs` | `Docs/NotionSpecifications`（仕様書ビューア） |
| `Scripts/SinfoniaOperator/SinfoniaOperatorSettings.cs` `SinfoniaOperatorWindow.cs` | `SinfoniaOperator/sinfonia-operator.env.json` など |
| `Scripts/Utility/SolutionProjectInjector.cs` | `SinfoniaOperator/*.csproj` を .sln に足す（`../SinfoniaOperator/...` に） |
| `Scripts/Utility/SharedSecrets.cs`、`AssetManagement/Settings/DriveImport*`、`DriveImportManifest.cs` | `UserSettings/KillChord/secrets.json`（共通の秘密ファイル。3.7） |
| `Scripts/AutoBuilder/AutoBuilder.cs` + `ProjectSettings/KillChord/AutoBuilderSettings.asset` | 成果物 `../Builds`、`Builds/Release/...` |
| `AIDebugPlay/AIDebugQaApi.cs` | `projectPath` を外部に返す（AIデバッグ） |
| Unity 側で変更不要 | `TicketSystemSettings`（UserSettings は Unity 内のまま）、`CsvImporter`（Assets 相対）、DriveImportSync（Assets 内の取り込み先だけ。Drive 側は変更なし） |

### 3.6 Unity の外のツール
| ファイル | 依存 | 直し方 |
| --- | --- | --- |
| `SinfoniaOperator/SinfoniaOperator.Core/*.csproj` | DLL を `..\..\Assets\Editor\Plugins\SinfoniaOperator\` に置く | `..\..\Unity\Assets\...` |
| `SinfoniaOperator/SinfoniaOperator.Core/OperatorConfig.cs`、`scripts/notion/apply_entry.py` | `UserSettings/KillChord/secrets.json`（ルート基準） | `Unity/UserSettings/...`（3.7） |
| `SinfoniaOperator/*/ExporterOptions.cs` `SinfoniaOperator.cs` | `.git` からルート探索 → `Docs/...` | 変更なし |
| `RoslynAnalyzers/SkcAnalyzers/*.csproj` `CommittedDllTests.cs` | DLL を `Assets/Editor/Roslyn/` に置く・検証 | `Unity/Assets/...`。アナライザ本体（`SkcSyntax.cs` `NamespaceFolderAnalyzer.cs`）は Unity が渡す `Assets/...` 相対パスで判定するので変更なし |
| `HomePage/src/pages/credit.astro` | `../../../Assets/StreamingAssets/Credits/credits.json` | `../../../Unity/Assets/...`。`MemberJsonRepository.cs` のコメントも |
| `BuildRunner/*.ps1`（→ `Build/Runner/`） | `$ProjectRoot = 1つ上`、`ProjectSettings/ProjectVersion.txt` | 2つ上をルート、`Unity\ProjectSettings\...` |
| `scripts/harness/unity-preflight.mjs` `session-start.mjs`、`.agents/skills/skc-ai-debug-attack-queue/scripts/qa-transport.mjs` | `--project-path <ルート>`、`ProjectSettings/ProjectVersion.txt`、`Assets` | `<ルート>/Unity` |
| `scripts/harness/check_harness.py`、`scripts/component-menu/*.py`、`scripts/demo-master/*.py`（テスト含む） | `Assets/Scripts/DesignPhilosophy.md` など、`git ls-files Assets/*.cs` | `Unity/Assets/...` |
| `scripts/notion/spec_query.py` `spec_mcp.py` `build_spec_catalog.py`、`.mcp.json`、`.claude/settings.json` のフック | `Docs/NotionSpecifications`、`scripts/...` | 変更なし（Docs・scripts は動かさない） |
| `.anatomia/layers.json` `.augur/tests.config.json` `.coderabbit.yaml` | `Assets/...` の glob | `Unity/Assets/...` |
| `spec/domains/*.json`（10件）`spec/test/machine-test-runner-design.md` | `Assets/...` のパス | `Unity/Assets/...` |
| es-agent（`todo.toml` 等。PC と /mnt/project-files にある） | リポジトリ内パスの記述 | 文字列だけ。動作には影響なし |

### 3.7 資料・エージェント規則
- `AGENTS.md`（設計思想・コード規約へのリンク、`unity --project-path`）、`README.md`、`Docs/agent/README.md`、`.agents/skills/*`（10件）、`.claude/skills/*`、`.codex/skills/*`、各 README（BuildRunner・RoslynAnalyzers・Conductor・SinfoniaOperator の3CLI）。リンクと手順のパスを直す。`check_harness.py` がリンク切れを検出するのでCIで確かめられる。
- Notion「プロジェクト ドキュメント」の開発ツール系ページ（初期化手順・ビルド・AutoBuilder・Conductor・SinfoniaOperator・AIエージェント向け参照先一覧）。Notion の書き込みロックを取ってから別手順で直す。

### 3.8 PC と外部の設定（リポジトリの外）
- Unity Hub のプロジェクト登録: `C:\Users\takut\GameProject\SymphonyKillChord` → `...\SymphonyKillChord\Unity`。
- Unity CLI: `unity open` / `--project-path` を `...\Unity` に。
- IDE（Rider / VS）: .sln が `Unity\` に出来るので開き直す。
- 自前ランナー（作業フォルダ・`C:\SKCBuilder`）の `Library`。
- Unity Cloud / Addressables のビルドパス、CRI の出力先（CRI プロジェクト内の設定。非公開リポジトリなのでPCで確認）。
- ブランチ: 実験の開発用 master `feature/experiment/play-experience/master`（develop Draft #2892）。ほかに開いている PR は無い（11-30 時点）。

## 4. 移行手順（実施内容と残り）

1. **済** feature-flow で1本の PR。コミット1は移動だけ、コミット2でパス修正・`RepositoryPaths`（Editor のリポジトリルート解決）・セットアップの移行処理・バイナリの再ビルド・資料。
   - 移行処理は `Setup.bat`（`Setup-Project.ps1` / `.sh`）の「構成変更前の場所に残ったものの移行」。Unity が開いていると止まる。ルートに残った `Library` `Temp` `Logs` `UserSettings` `obj` を `KillChordUnity\` へ移す（移動先が既にあれば警告して残す）。旧サブモジュールの作業フォルダは変更が無ければ消して新しい場所へ取り直す（変更があればエラーで止まる）。`Builds\` を `Build\` へ移す。旧 `BuildRunner\` のランナー本体（git 管理外）を `KillChordUnity\BuildRunner\` へ移す（ランナー起動中は止まる）。
   - CI の自前ランナーは BuildAndRelease の中で旧ルートの `Library` を `KillChordUnity\Library` へ移す。
   - 確認済み（クラウド）: check_harness 0件、Tools の Python テスト全件、node テスト 8件、Conductor の ctest 4件（Linux）、アナライザのテスト 35件、check_launcher_scripts、check_component_menu、Setup-Project.sh の構文。exe（Conductor は MinGW、SinfoniaOperator は dotnet 10）は再ビルド済みで、Windows での起動は未確認。
2. master へセルフマージ → develop Draft PR に `version:minor` → **ユーザーが develop にマージ**。
3. **PC の本クローンで確認**（ビルドが走っていないことを確かめてから）: Unity を閉じる → `git pull` → `Setup.bat` → Unity Hub の登録を `...\SymphonyKillChord\KillChordUnity` に → `unity open --project-path KillChordUnity` → `unity status --until-ready` → `unity recompile`。Conductor の「Unity を開く」「CRI を開く」も確認。
4. 自前ランナー: `KillChordUnity\BuildRunner` で起動し直し、BuildAndRelease を Dev Windows で1回。
5. 実験ブランチ: develop を `feature/experiment/play-experience/master` へ**マージ**で取り込む（`-c merge.renameLimit=20000`）。実験側で足したファイルが旧パス（ルートの `Assets/`）に残っていないかを確かめる。
6. Notion の開発ツール系ページを直す（ロック取得後）。

## 5. リスク
- PC で `git pull` しただけでは gitignore 対象の `Library`（数十GB）とサブモジュールの作業フォルダが旧位置に残る。移行スクリプトなしで Unity を開くと全再インポートになり、容量も二重に使う。
- `.gitignore` の書き換えを誤ると `Unity/Library` などを誤ってコミットする。PR の差分のファイル数で確かめる。
- Unity の .meta は Assets 内の相対で決まるため、Unity/ ごと動かせば GUID は変わらない（参照は壊れない）。
- 実験ブランチとの差分が大きいほど取り込みで衝突が増える。
