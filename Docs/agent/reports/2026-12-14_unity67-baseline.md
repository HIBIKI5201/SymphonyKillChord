# Unity 6.7 移行 ベースライン調査（Unity 6.3 時点）

- 実施: 2026-12-14、ブランチ `feature/release/unity-6_7-upgrade/agent`（起点 `9df4a0800`）、Unity 6000.3.10f1
- 手順: Drive 計画書「01_事前調査・移行前修正（Unity 6.3側）」の Step 1。出力先は計画書の `Docs/agent/unity67-baseline.log` ではなく、Docs/agent の構成規則に合わせてこのファイルにした。
- 対象外: `Library/`・`Temp/`・`Logs/`。サードパーティ（AssetStoreTools）を含む全一致を載せる。ただし 6 の asmdef は一致ファイル名だけにした（周辺行込みだと 900 行を超えるため）。

## 要点

| 観点 | 結果 | 次の扱い |
| --- | --- | --- |
| 旧 `Execute(ScriptableRenderContext, ref RenderingData)` | 自社は `BitonicPixelSortingFeatureMod.cs:74` の 1 件。パッケージ `com.ruccho.bitonicpixelsorter.urp` にも 1 件。VRM の `MToonOutlineRenderPass.cs` は `!UNITY_6000_0_OR_NEWER` で既に無効 | 01 で `#if !UNITY_6000_4_OR_NEWER` ガード、`.urp` パッケージ削除（本体パッケージは研究用シェーダーのため残す） |
| InstanceID・旧 Find API | 自社: `AIDebugUi.cs`、`SkillEffectParameterGrowthStepSettingDrawer.cs:111`、`ScriptableObjectAddressableLoader.cs:224`、`SourceDataProviderRepositoryResolver.cs:388`、研究用 `PlayerTest.cs`・`EnemyTest.cs`、`FindFirstObjectByType` 多数 | 02 で移行 |
| 6.6–6.7 削除・エラー化 API | `DEVELOPMENT_BUILD` が `MusicSyncView.cs:109`・`DevLog.cs:16,27` の 3 件。ほかは 0 件 | 02 で置換を判断 |
| BuildProfile・PlayerSettings.Android・InputSystem | AutoBuilder 群・`AndroidReleaseSigning.cs`・`AIDebugAttackQueue.cs`・`NavigationInputModeObserver.cs` | 02 の初回コンパイルで確認 |
| Roslyn アナライザ | 実体は `KillChordUnity/RoslynAnalyzers`（計画書の `RoslynAnalyzers/` は無い）。Unity 側は `Assets/Editor/Roslyn/SkcAnalyzers.dll` | — |

## ベースラインテスト

- `dotnet test KillChordUnity/RoslynAnalyzers/SkcAnalyzers.Tests/SkcAnalyzers.Tests.csproj`: 合格 35 / 失敗 0
- `python KillChordConductor/Tools/harness/check_harness.py`: 0 error(s)
- `node --test KillChordConductor/Tools/harness/unity-preflight.test.mjs`: pass 7 / fail 0

## rg の生出力

```text
## 1. 6000.3 固定文字列と UNITY_6000_ マクロ
./KillChordConductor/ui/dev-mock.js:79:      unity: { projectVersion: "6000.3.10f1", revision: "e35f0c77bd8e", cli: fresh ? "" : "C://Program Files//Unity CLI//unity.exe",
./KillChordConductor/ui/dev-mock.js:80:        editor: fresh ? "" : "C://Program Files//Unity//Hub//Editor//6000.3.10f1//Editor//Unity.exe", isOpen: false,
./KillChordConductor/ui/dev-mock.js:81:        hubInstallUrl: "unityhub://6000.3.10f1/e35f0c77bd8e" },
./KillChordConductor/ui/dev-mock.js:107:      case "unity open": return fresh ? fail(3, "Unity 6000.3.10f1 が見つかりません。conductor unity install で Unity Hub から入れてください。") : ok("Unity CLI で Unity 6000.3.10f1 を開いています。/n");
./KillChordConductor/ui/dev-mock.js:108:      case "unity install": return ok("Unity Hub で Unity 6000.3.10f1 を入れる画面を開きました。/n");
./Docs/agent/analysis/omnipotens/2026-07-18_symphony-kill-chord/spec/setup/reproducible-build.md:6:- Unity Editor: `6000.3.10f1`。
./.github/workflows/BuildAndRelease.yml:1038:          # 例: .../6000.3.10f1/Unity.app/Contents/MacOS/Unity → バージョンルートは .../6000.3.10f1
./Docs/agent/analysis/omnipotens/2026-07-18_symphony-kill-chord/spec/plan/00-source-manifest.md:10:- Unity editor declaration: `6000.3.10f1 (e35f0c77bd8e)`
./Docs/agent/handoffs/ワークフローページ改修計画_2026-08-24.md:37:| `ワークフロー/Unity導入方法` | UnityHubのバージョン（`6000.3.10f1`）、Androidモジュール、AssetStoreToolsのunitypackage導入 | 事実上プログラマー向け。リポジトリの取得手順が無い |
./Docs/agent/handoffs/ワークフローページ改修計画_2026-08-24.md:46:2. UnityHubとエディタのインストール（`6000.3.10f1`、Android Build Support）
./Docs/agent/handoffs/ストア仮登録_手順と事前決定事項_2026-08-14.md:174:- Unity `6000.3.10f1`
./Docs/agent/handoffs/2026-11-03_logic-graph-debugger-plan.md:14:- プロジェクトの Unity は `6000.3.10f1`（Unity 6.3 LTS）。
./Docs/agent/reports/2026-11-01_develop-editor-verification.md:7:- 確認方法: Unity 6000.3.10f1 を `uloop launch` で起動し、コンパイル、EditMode テスト、プレハブ・シーン・データの静的確認、PlayMode（裏世界ハブ経由の戦闘）を行った。
./Docs/agent/reports/2026-11-12_cli-launcher-and-spec-viewer.md:130:- Unity は 6000.3.10f1。UI Toolkit に Markdown 表示の部品は無い。
./Docs/agent/reports/2026-11-24_killchord-conductor-design.md:70:│ │ develop（最新から 3 コミット遅れ）  未コミット 0  サブモジュール ✓  Unity 6000.3.10f1 ✓ │ │
./Docs/agent/reports/2026-11-12_uloop-replacement.md:84:   - ⭐ 上げる（`unity pipeline upgrade`）。`script eval`・`console get`・`capture` などが古い版に無いおそれがある。Unity 6000.3.10f1 は対応範囲内。
./Docs/agent/reports/2026-12-02_build-layout-and-asset-budget.md:10:直近のローカル Android Addressables ビルド出力（Unity `6000.3.10f1`、Addressables `2.9.1`、`2026-11-30` 時点）と `KillChordUnity/Assets/StreamingAssets` の実測集計は次の通り（IL2CPP ネイティブコード・エンジンランタイムは含まない下限値）。
./Docs/agent/analysis/omnipotens/2026-07-18_symphony-kill-chord/spec/data/tool-manifest.json:8:    "unity": "6000.3.10f1"
./KillChordConductor/Tools/build-layout/test_analyze_build_layout.py:18:            "UnityVersion": "6000.3.10f1",
./Docs/agent/analysis/omnipotens/2026-07-18_symphony-kill-chord/report/stages/00-最終まとめ.html:73:<li>Unity editor declaration: <code>6000.3.10f1 (e35f0c77bd8e)</code></li>
./Docs/agent/analysis/omnipotens/2026-07-18_symphony-kill-chord/report/omnipotens-final.html:73:<li>Unity editor declaration: <code>6000.3.10f1 (e35f0c77bd8e)</code></li>
./KillChordConductor/tests/CoreTests.cpp:343:        ExpectEqual("6000.3.10f1", ParseUnityProjectVersion("m_EditorVersion: 6000.3.10f1/r/nm_EditorVersionWithRevision: x/r/n"), "Unity の版");
./KillChordConductor/tests/CoreTests.cpp:431:        const char* text = "m_EditorVersion: 6000.3.10f1/r/nm_EditorVersionWithRevision: 6000.3.10f1 (e35f0c77bd8e)/r/n";
./KillChordConductor/tests/CoreTests.cpp:433:        ExpectEqual("", ParseUnityRevision("m_EditorVersion: 6000.3.10f1/n"), "リビジョンが無い");
./KillChordConductor/tests/CoreTests.cpp:434:        ExpectEqual("unityhub://6000.3.10f1/e35f0c77bd8e", UnityHubInstallUrl("6000.3.10f1", "e35f0c77bd8e"), "Unity Hub の URL");
./KillChordConductor/tests/CoreTests.cpp:435:        ExpectEqual("", UnityHubInstallUrl("6000.3.10f1", ""), "リビジョンが無ければ空");
./KillChordConductor/tests/CoreTests.cpp:438:        status.UnityVersion = "6000.3.10f1";
./KillChordConductor/tests/CoreTests.cpp:450:        Expect(json.find("unityhub://6000.3.10f1/e35f0c77bd8e") != std::string::npos, "Unity Hub の URL を JSON に入れる");
./KillChordUnity/ProjectSettings/ProjectVersion.txt:1:m_EditorVersion: 6000.3.10f1
./KillChordUnity/ProjectSettings/ProjectVersion.txt:2:m_EditorVersionWithRevision: 6000.3.10f1 (e35f0c77bd8e)
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Editor/EditorExtension/DrawIconInHierarchy.cs:19:#if UNITY_6000_4_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Editor/EditorExtension/DrawIconInHierarchy.cs:27:#if UNITY_6000_4_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Editor/EditorExtension/DrawIconInHierarchy.cs:34:#if UNITY_6000_3_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Editor/Cloth/MagicaClothEditor.cs:103:#if UNITY_6000_3_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Editor/Cloth/ClothEditorManager.cs:182:#if UNITY_6000_3_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/NativeCollection/ExSimpleNativeArray.cs:10:#if UNITY_6000_5_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/NativeCollection/ExSimpleNativeArray.cs:265:#if UNITY_6000_5_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/NativeCollection/ExSimpleNativeArray.cs:305:#if UNITY_6000_5_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/NativeCollection/ExSimpleNativeArray.cs:361:#if UNITY_6000_5_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/NativeCollection/ExSimpleNativeArray.cs:432:#if UNITY_6000_5_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/NativeCollection/ExSimpleNativeArray.cs:466:#if UNITY_6000_5_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/NativeCollection/ExNativeArray.cs:11:#if UNITY_6000_5_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/NativeCollection/ExNativeArray.cs:239:#if UNITY_6000_5_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/NativeCollection/ExNativeArray.cs:307:#if UNITY_6000_5_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/NativeCollection/ExNativeArray.cs:348:#if UNITY_6000_5_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/NativeCollection/ExNativeArray.cs:491:#if UNITY_6000_5_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/NativeCollection/ExNativeArray.cs:525:#if UNITY_6000_5_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/Data/MagicaObjectId.cs:18:#if UNITY_6000_4_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/Data/MagicaObjectId.cs:89:#if UNITY_6000_4_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Example (Can be deleted)/Common/Scripts/CreateSingleton.cs:49:#if UNITY_6000_4_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/MToon10/Runtime/MToonOutlineRenderPass.cs:1:#if MTOON_URP && !UNITY_6000_0_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/MToon10/Runtime/MToonOutlineRenderFeature.cs:9:#if UNITY_6000_0_OR_NEWER
./KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/MToon10/Runtime/MToonOutlineRenderFeature.cs:19:#if UNITY_6000_0_OR_NEWER

## 2. InstanceID / 旧 Find* API
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/UI/RhythmGuideInitializer.cs:526:            InGamePlayDirector inGamePlayDirector = FindFirstObjectByType<InGamePlayDirector>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Skill/SkillInitializer.cs:275:                InGamePlayDirector inGamePlayDirector = FindFirstObjectByType<InGamePlayDirector>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Sequence/SequenceInitializationModule.cs:53:            _stageSequenceView = FindFirstObjectByType<StageSequenceView>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Sequence/SequenceInitializationModule.cs:54:            _stageSequenceMessageView = FindFirstObjectByType<StageSequenceMessageView>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Sequence/SequenceInitializationModule.cs:55:            _stageStartFadeView = FindFirstObjectByType<StageStartFadeView>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Sequence/SequenceInitializationModule.cs:56:            _stageResultView = FindFirstObjectByType<StageResultView>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Sequence/SequenceInitializationModule.cs:57:            _inGamePlayDirector = FindFirstObjectByType<InGamePlayDirector>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Sequence/SequenceInitializationModule.cs:58:            _stageSequenceVoiceView = FindFirstObjectByType<StageSequenceVoiceView>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Sequence/SequenceInitializationModule.cs:59:            _stageStartConstraintView = FindFirstObjectByType<StageStartConstraintView>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Sequence/SequenceInitializationModule.cs:60:            _playerInputView = FindFirstObjectByType<PlayerInputView>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Sequence/SequenceInitializationModule.cs:61:            _musicPlayer = FindFirstObjectByType<MusicPlayer>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Sequence/SequenceInitializationModule.cs:62:            _ambienceSoundView = FindFirstObjectByType<AmbienceSoundView>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Result/StageResultInitializationModule.cs:35:            StageResultView view = FindFirstObjectByType<StageResultView>();
KillChordUnity/Assets/DevelopProducts/Research/Pause/Scripts/PlayerTest.cs:8:        public int InstanceId => this.GetInstanceID();
KillChordUnity/Assets/DevelopProducts/Research/Pause/Scripts/EnemyTest.cs:8:        public int InstanceId => this.GetInstanceID();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Player/PlayerInitializer.cs:270:            InGamePlayDirector inGamePlayDirector = FindFirstObjectByType<InGamePlayDirector>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Player/PlayerInitializer.cs:451:                _cameraSystemView = FindFirstObjectByType<CameraSystemView>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Mission/InGameMissionInitializer.cs:457:            MobileInput mobileInput = FindFirstObjectByType<MobileInput>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Mission/InGameMissionInitializer.cs:604:            InGamePlayDirector playDirector = FindFirstObjectByType<InGamePlayDirector>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Enemy/ShellLifeCycle.cs:66:            if (!_musicSyncInitializer) _musicSyncInitializer = FindFirstObjectByType<MusicSyncInitializer>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Enemy/EnemyInitializer.cs:243:            InGamePlayDirector inGamePlayDirector = FindFirstObjectByType<InGamePlayDirector>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Enemy/EnemyInitializer.cs:504:            return FindFirstObjectByType<BossInitializer>(findObjectsInactive);
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Enemy/EnemyInitializer.cs:559:            BossInitializer initializer = GameObject.FindFirstObjectByType<BossInitializer>();
KillChordUnity/Assets/Scripts/Runtime/6.Composition/InGame/Camera/CameraSystemInitializer.cs:51:            MobileInput mobileInput = FindFirstObjectByType<MobileInput>();
KillChordUnity/Assets/DevelopProducts/Design/Persistent/Scripts/6.Composition/SceneInputViewInstaller.cs:18:            PersistentInputInstaller persistentInstaller = FindFirstObjectByType<PersistentInputInstaller>();
KillChordUnity/Assets/DevelopProducts/Design/Persistent/Scripts/6.Composition/InGameSceneInitializer.cs:14:            PersistentInputInstaller installer = FindFirstObjectByType<PersistentInputInstaller>();
KillChordUnity/Assets/Editor/Scripts/SourceDataProvider/Core/SourceDataProviderRepositoryResolver.cs:388:            if (target == null || !visitedInstanceIds.Add(target.GetInstanceID()))
KillChordUnity/Assets/Editor/Scripts/Skill/SkillEffectParameterGrowthStepSettingDrawer.cs:111:            string key = property.serializedObject.targetObject.GetInstanceID() + "|" + arrayPropertyPath;
KillChordUnity/Assets/Editor/AIDebugPlay/AIDebugUi.cs:26:            foreach (var button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.InstanceID))
KillChordUnity/Assets/Editor/AIDebugPlay/AIDebugUi.cs:31:                buttons.Add(Object(("instanceId", button.GetInstanceID()), ("path", Path(button.transform)),
KillChordUnity/Assets/Editor/AIDebugPlay/AIDebugUi.cs:35:            foreach (var label in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.InstanceID))
KillChordUnity/Assets/Editor/AIDebugPlay/AIDebugUi.cs:44:            foreach (var label in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.InstanceID))
KillChordUnity/Assets/Editor/AIDebugPlay/AIDebugUi.cs:67:            var button = EditorUtility.InstanceIDToObject(instanceId) as Button;
KillChordUnity/Assets/Scripts/Runtime/5.InfraStructure/Addressables/ScriptableObjectAddressableLoader.cs:224:            return context == null ? 0 : context.GetInstanceID();
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Editor/CriWareEditor.cs:21:		criWareInitializerList = FindObjectsByType<CriWareInitializer>(FindObjectsSortMode.InstanceID);
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Editor/CriWareEditor.cs:23:		criWareInitializerList = FindObjectsOfType<CriWareInitializer>();
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Editor/CriWareEditor.cs:45:		criWareErrorHandlerList = FindObjectsByType<CriWareErrorHandler>(FindObjectsSortMode.InstanceID);
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Editor/CriWareEditor.cs:47:		criWareErrorHandlerList = FindObjectsOfType<CriWareErrorHandler>();
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Editor/CriAtom/CriAtomWindow.cs:628:			atom = GameObject.FindObjectOfType<CriAtom>();
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Editor/CriAtom/CriAtomSourceEditor.cs:37:		atomComponent = (CriAtom)FindObjectOfType(typeof(CriAtom));
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Editor/CriAtom/CriAtomEditorUtilities.cs:80:			criInitializer = GameObject.FindObjectOfType<CriWareInitializer>();
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Editor/CriAtom/CriAtomEditorUtilities.cs:94:			criInitializer = GameObject.FindObjectOfType<CriWareInitializer>();
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Runtime/Scripts/CriAtom/Extension/CriAtomTimelinePreviewerExtension.cs:164:				GameObject.FindObjectsOfType(searchType)
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Runtime/Scripts/CriAtom/Extension/CriAtomTimelinePreviewerExtension.cs:169:			int suspectInstanceId = suspect.GetInstanceID();
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Runtime/Scripts/CriAtom/Extension/CriAtomTimelinePreviewerExtension.cs:203:			if (checkSubClass && property.objectReferenceValue.GetInstanceID() == suspect) {
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Runtime/Scripts/CriAtom/Extension/CriAtomTimelinePreviewerExtension.cs:206:				return (property.objectReferenceValue as Component)?.gameObject.GetInstanceID() == suspect;
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Runtime/Scripts/CriAtom/Extension/CriAtomTimelinePreviewerExtension.cs:208:			return property.objectReferenceValue?.GetInstanceID() == suspect;
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Runtime/Scripts/CriAtom/Extension/CriAtomMixerBehaviour.cs:82:					criInitializer = GameObject.FindObjectOfType<CriWareInitializer>();
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Runtime/Scripts/CriAtom/Extension/CriAtomMixerBehaviour.cs:94:						GameObject.FindObjectsOfType<CriAtomListener>()
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Runtime/Scripts/CriAtom/Extension/CriAtomMixerBehaviour.cs:469:			this.atom = UnityEngine.Object.FindObjectOfType<CriAtom>();
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Runtime/Scripts/CriAtom/Extension/CriAtomClip.cs:42:			atom = UnityEngine.Object.FindObjectOfType<CriAtom>();
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Editor/EditorExtension/DrawIconInHierarchy.cs:37:            GameObject obj = UnityEditor.EditorUtility.InstanceIDToObject(instanceId) as GameObject;
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Editor/Cloth/MagicaClothEditor.cs:106:                bool inProject = AssetDatabase.Contains(cloth.gameObject.GetInstanceID());
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Editor/Cloth/ClothEditorManager.cs:185:            if (Selection.Contains(component.gameObject.GetInstanceID()))
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Utility/Data/MagicaObjectId.cs:94:            return new MagicaObjectId(obj.GetInstanceID());
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Example (Can be deleted)/Common/Scripts/CreateSingleton.cs:52:                    instance = FindFirstObjectByType<T>();
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Example (Can be deleted)/Common/Scripts/CreateSingleton.cs:54:                    instance = FindObjectOfType<T>();
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Manager/TransformManager/TransformData.cs:391:        /// transform.GetInstanceID()のリストが必要
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Core/Cloth/CustomSkinningSettings.cs:73:                hash += t?.GetInstanceID() ?? 0;
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Runtime/FastSpringBone/FastSpringBoneService.cs:55:                _instance = FindFirstObjectByType<FastSpringBoneService>();
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Runtime/FastSpringBone/FastSpringBoneService.cs:57:                _instance = FindObjectOfType<FastSpringBoneService>();
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Runtime/Components/SpringBone/VRM10SpringBoneCollider.cs:35:        public bool IsSelected => GetInstanceID() == SelectedGuid;
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Editor/Components/SpringBone/SelectedGUI.cs:84:                    var id = element.objectReferenceValue.GetInstanceID();
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Editor/Components/SpringBone/SpringBoneTreeView.cs:257:                        Handles.SphereHandleCap(collider.GetInstanceID(), collider.Offset, Quaternion.identity, collider.Radius * 2, Event.current.type);
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Editor/Components/SpringBone/SpringBoneTreeView.cs:262:                        Handles.SphereHandleCap(collider.GetInstanceID(), collider.Offset, Quaternion.identity, collider.Radius * 2, Event.current.type);
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Editor/Components/SpringBone/SpringBoneTreeView.cs:263:                        Handles.SphereHandleCap(collider.GetInstanceID(), collider.Tail, Quaternion.identity, collider.Radius * 2, Event.current.type);
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Editor/Components/SpringBone/SpringBoneTreeView.cs:270:            var isHover = HandleUtility.nearestControl == collider.GetInstanceID();
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Editor/Components/SpringBone/SpringBoneTreeView.cs:283:                    Handles.CubeHandleCap(joint.GetInstanceID(), joint.transform.position, joint.transform.rotation,
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Editor/Components/SpringBone/SpringBoneTreeView.cs:294:                    Handles.SphereHandleCap(joint.GetInstanceID(), joint.transform.position, joint.transform.rotation,
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Editor/Components/SpringBone/SpringBoneTreeView.cs:300:            var isHover = HandleUtility.nearestControl == joint.GetInstanceID();
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Runtime/Components/Expression/MorphTargetBindingMerger/MorphTargetIdentifier.cs:32:            TargetRendererInstanceId = targetRenderer.GetInstanceID();
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Runtime/Components/Expression/Preview/PreviewSceneManager.cs:31:            var managers = GameObject.FindObjectsByType<PreviewSceneManager>(FindObjectsSortMode.InstanceID);
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Runtime/Components/Expression/Preview/PreviewSceneManager.cs:33:            var managers = GameObject.FindObjectsOfType<PreviewSceneManager>();

## 3. URP Compatibility Mode / IVolume / 旧 Execute
KillChordUnity/Assets/DevelopProducts/Research/RenderingExtension/Scripts/Runtime/BitonicPixelSortingFeatureMod.cs:74:            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/MToon10/Runtime/MToonOutlineRenderPass.cs:20:        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)

## 4. 6.6-6.7 削除・エラー化 API
KillChordUnity/Assets/Scripts/Runtime/4.View/InGame/Music/MusicSyncView.cs:109:#if UNITY_EDITOR || DEVELOPMENT_BUILD
KillChordUnity/Assets/Scripts/Runtime/0.Utility/Diagnostics/DevLog.cs:16:        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
KillChordUnity/Assets/Scripts/Runtime/0.Utility/Diagnostics/DevLog.cs:27:        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]

## 5. BuildPipeline / BuildProfile / PlayerSettings.Android / InputSystem
KillChordUnity/Assets/Editor/Scripts/SourceDataProvider/Core/GameDataVariantProfiles.cs:33:        public static GameDataVariant GetVariant(BuildProfile profile)
KillChordUnity/Assets/Editor/Scripts/SourceDataProvider/Core/GameDataVariantProfiles.cs:51:            return GetVariant(BuildProfile.GetActiveBuildProfile());
KillChordUnity/Assets/Editor/Scripts/SourceDataProvider/Core/GameDataVariantProfiles.cs:61:        public static bool SynchronizeDemoScenes(BuildProfile profile)
KillChordUnity/Assets/Editor/Scripts/SourceDataProvider/Core/GameDataVariantProfiles.cs:92:            return SynchronizeDemoScenes(BuildProfile.GetActiveBuildProfile());
KillChordUnity/Assets/Editor/Scripts/Build/BuildProfileToolbar.cs:34:                CreateContent(BuildProfile.GetActiveBuildProfile()),
KillChordUnity/Assets/Editor/Scripts/Build/BuildProfileToolbar.cs:83:            BuildProfile activeProfile = BuildProfile.GetActiveBuildProfile();
KillChordUnity/Assets/Editor/Scripts/Build/BuildProfileToolbar.cs:86:            foreach (BuildProfile profile in FindProfiles())
KillChordUnity/Assets/Editor/Scripts/Build/BuildProfileToolbar.cs:88:                BuildProfile targetProfile = profile;
KillChordUnity/Assets/Editor/Scripts/Build/BuildProfileToolbar.cs:107:        private static void SelectProfile(BuildProfile profile)
KillChordUnity/Assets/Editor/Scripts/Build/BuildProfileToolbar.cs:109:            BuildProfile activeProfile = BuildProfile.GetActiveBuildProfile();
KillChordUnity/Assets/Editor/Scripts/Build/BuildProfileToolbar.cs:122:            BuildProfile.SetActiveBuildProfile(profile);
KillChordUnity/Assets/Editor/Scripts/Build/BuildProfileToolbar.cs:139:        private static bool ConfirmPlatformSwitch(BuildProfile currentProfile, BuildProfile nextProfile)
KillChordUnity/Assets/Editor/Scripts/Build/BuildProfileToolbar.cs:160:        private static string GetPlatformName(BuildProfile profile)
KillChordUnity/Assets/Editor/Scripts/Build/BuildProfileToolbar.cs:175:        private static IEnumerable<BuildProfile> FindProfiles()
KillChordUnity/Assets/Editor/Scripts/Build/BuildProfileToolbar.cs:177:            return AssetDatabase.FindAssets($"t:{nameof(BuildProfile)}")
KillChordUnity/Assets/Editor/Scripts/Build/BuildProfileToolbar.cs:179:                .Select(AssetDatabase.LoadAssetAtPath<BuildProfile>)
KillChordUnity/Assets/Editor/Scripts/Build/BuildProfileToolbar.cs:241:        private static MainToolbarContent CreateContent(BuildProfile profile)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/BuildVersionSettings.cs:37:                _savedAndroidVersionCode = PlayerSettings.Android.bundleVersionCode;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/BuildVersionSettings.cs:44:            PlayerSettings.Android.bundleVersionCode = versionCode;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/BuildVersionSettings.cs:116:            PlayerSettings.Android.bundleVersionCode = _savedAndroidVersionCode;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildWindow.cs:60:            BuildProfile[] profiles = settings.GetProfiles(slot);
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:155:        public static void Run(string path, BuildProfile[] profiles, bool isBatchMode = false)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:473:                BuildProfile profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(assetPath);
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:491:                BuildProfile.SetActiveBuildProfile(profile);
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:575:                        "実際のプレイヤービルド処理(BuildPipeline.BuildPlayer)を開始。" +
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:582:                            $"[{nameof(AutoBuildExecuter)}] About to call BuildPipeline.BuildPlayer for profile: {profile.name}");
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:608:                            report = BuildPipeline.BuildPlayer(options);
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:705:            BuildTargetGroup activeGroup = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:734:                        $"isBuildingPlayer={BuildPipeline.isBuildingPlayer}");
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:747:                if (BuildPipeline.isBuildingPlayer)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:974:        public static BuildPlayerWithProfileOptions CreateBuildPlayerOptions(BuildProfile profile, string path = null)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:994:            BuildProfile activeProfile = BuildProfile.GetActiveBuildProfile();
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:1093:            BuildProfile originalProfile = null;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:1097:                originalProfile = AssetDatabase.LoadAssetAtPath<BuildProfile>(assetPath);
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:1107:                if (BuildProfile.GetActiveBuildProfile() != originalProfile)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuildExecuter.cs:1109:                    BuildProfile.SetActiveBuildProfile(originalProfile);
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:26:        public BuildProfile[] ReleaseMasterBuildProfiles;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:32:        public BuildProfile[] ReleaseDevelopBuildProfiles;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:35:        public BuildProfile[] DemoMasterBuildProfiles;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:38:        public BuildProfile[] DemoDevelopBuildProfiles;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:44:        public BuildProfile[] ExhibitionMasterBuildProfiles;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:47:        public BuildProfile[] SteamDemoMasterBuildProfiles;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:50:        public BuildProfile[] SteamDemoDevelopBuildProfiles;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:93:        public static bool IsBuildProfilesValid(BuildProfile[] profiles)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:101:        public static bool IsBuildProfilesNullOrEmpty(BuildProfile[] profiles)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:109:        public static bool HasEmptyBuildProfile(BuildProfile[] profiles)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:111:            foreach (BuildProfile profile in profiles)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:125:        public static bool HasDuplicateBuildProfiles(BuildProfile[] profiles)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:127:            HashSet<BuildProfile> uniqueProfiles = new();
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:129:            foreach (BuildProfile profile in profiles)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderSettings.cs:193:        internal BuildProfile[] GetProfiles(AutoBuildSlot slot)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilderProvider.cs:67:            BuildProfile[] profiles = settings.GetProfiles(slot);
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilder.cs:62:            BuildProfile[] profiles = CollectProfiles(settings, variant, modes);
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilder.cs:130:                $"[{nameof(AutoBuilder)}] Starting multiple builds process via BuildProfile. " +
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilder.cs:148:            BuildProfile[] profiles = CollectProfiles(settings, variant, modes);
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilder.cs:246:        private static BuildProfile[] CollectProfiles(
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilder.cs:251:            List<BuildProfile> profiles = new();
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilder.cs:259:                profiles.AddRange((settings.GetProfiles(slot) ?? Array.Empty<BuildProfile>())
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilder.cs:274:        private static BuildProfile[] FilterProfiles(
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilder.cs:275:            BuildProfile[] profiles,
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilder.cs:314:        private static bool ValidateProfileVariants(IEnumerable<BuildProfile> profiles, AutoBuildVariant variant)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilder.cs:323:            foreach (BuildProfile profile in profiles)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AutoBuilder.cs:352:        private static bool HasDefine(BuildProfile profile, string define)
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AndroidReleaseSigning.cs:77:                _savedUseCustomKeystore = PlayerSettings.Android.useCustomKeystore;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AndroidReleaseSigning.cs:78:                _savedKeystoreName = PlayerSettings.Android.keystoreName;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AndroidReleaseSigning.cs:79:                _savedKeyaliasName = PlayerSettings.Android.keyaliasName;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AndroidReleaseSigning.cs:83:            PlayerSettings.Android.useCustomKeystore = true;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AndroidReleaseSigning.cs:84:            PlayerSettings.Android.keystoreName = keystorePath;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AndroidReleaseSigning.cs:85:            PlayerSettings.Android.keystorePass = keystorePass;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AndroidReleaseSigning.cs:86:            PlayerSettings.Android.keyaliasName = keyaliasName;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AndroidReleaseSigning.cs:87:            PlayerSettings.Android.keyaliasPass = keyaliasPass;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AndroidReleaseSigning.cs:103:            PlayerSettings.Android.useCustomKeystore = _savedUseCustomKeystore;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AndroidReleaseSigning.cs:104:            PlayerSettings.Android.keystoreName = _savedKeystoreName;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AndroidReleaseSigning.cs:105:            PlayerSettings.Android.keyaliasName = _savedKeyaliasName;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AndroidReleaseSigning.cs:106:            PlayerSettings.Android.keystorePass = string.Empty;
KillChordUnity/Assets/Editor/Scripts/AutoBuilder/AndroidReleaseSigning.cs:107:            PlayerSettings.Android.keyaliasPass = string.Empty;
KillChordUnity/Assets/Editor/Scripts/Addressables/AddressableStoreBuildValidator.cs:185:            BuildProfile activeProfile = BuildProfile.GetActiveBuildProfile();
KillChordUnity/Assets/Editor/ProjectSetup/ProjectSetupChecker.cs:87:            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
KillChordUnity/Assets/Editor/AIDebugPlay/AIDebugAttackQueue.cs:10:using UnityEngine.InputSystem.LowLevel;
KillChordUnity/Assets/Editor/AIDebugPlay/AIDebugAttackQueue.cs:94:            InputSystem.onAfterUpdate -= HandleInputUpdate;
KillChordUnity/Assets/Editor/AIDebugPlay/AIDebugAttackQueue.cs:95:            InputSystem.onAfterUpdate += HandleInputUpdate;
KillChordUnity/Assets/Editor/AIDebugPlay/AIDebugAttackQueue.cs:725:            if (!_isPressHeld) { InputSystem.onAfterUpdate -= HandleInputUpdate; }
KillChordUnity/Assets/Editor/AIDebugPlay/AIDebugAttackDiagnostics.cs:5:using UnityEngine.InputSystem.LowLevel;
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Editor/BuildClass.cs:13:            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
KillChordUnity/Assets/Scripts/Runtime/4.View/OutGame/Navigation/NavigationInputModeObserver.cs:30:            InputSystem.onAfterUpdate += HandleAfterUpdate;
KillChordUnity/Assets/Scripts/Runtime/4.View/OutGame/Navigation/NavigationInputModeObserver.cs:45:            InputSystem.onAfterUpdate -= HandleAfterUpdate;


## 6. .asmdef（versionDefines / overrideReferences / precompiledReferences / UNITY_6000 / inputsystem に一致したファイル）
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Editor/CriMw.CriWare.Editor.asmdef
KillChordUnity/Assets/AssetStoreTools/CRIMW/CriWare/Runtime/CriMw.CriWare.Runtime.asmdef
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Example (Can be deleted)/Common/Scripts/Editor/ShaderGraph/MagicaCloth2UPMImporterShaderGraph.asmdef
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Example (Can be deleted)/Common/Scripts/MagicaCloth2Example.asmdef
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/MagicaCloth2.asmdef
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Editor/MagicaCloth2.Editor.asmdef
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Editor/UnityPackageImporter/Burst/MagicaCloth2UPMImporterBurst.asmdef
KillChordUnity/Assets/AssetStoreTools/MagicaCloth2/Scripts/Editor/UnityPackageImporter/Collections/MagicaCloth2UPMImporterCollections.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/UniGLTF/Editor/UniGLTF.Editor.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/UniGLTF/Editor/UniHumanoid/UniHumanoid.Editor.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/UniGLTF/Runtime/SpringBoneJobs/SpringBoneJobs.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/UniGLTF/Runtime/UniGLTF.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/UniGLTF/Runtime/UniHumanoid/UniHumanoid.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/UniGLTF/Runtime/Utils/UniGLTF.Utils.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/UniGLTF/Tests/UniGLTF.Tests.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/UniGLTF/Tests/UniHumanoid/UniHumanoid.Editor.Tests.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/UniGLTF/UniUnlit/Editor/UniGLTF.UniUnlit.Editor.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/UniGLTF/UniUnlit/Runtime/UniGLTF.UniUnlit.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Editor/VRM10.Editor.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/MToon10/Editor/VRM10.MToon10.Editor.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/MToon10/Runtime/VRM10.MToon10.Runtime.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/MToon10/Tests/VRM10.MToon10.Tests.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Runtime/FastSpringBone/FastSpringBone10.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Runtime/VRM10.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/Tests/VRM10.Tests.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/vrmlib/Runtime/VrmLib.asmdef
KillChordUnity/Assets/AssetStoreTools/VRM Inporter/VRM10/vrmlib/Tests/VrmLib.Tests.asmdef
KillChordUnity/Assets/DevelopProducts/Design/Architecture/Scripts/DevelopProducts-Architecture.asmdef
KillChordUnity/Assets/DevelopProducts/Mocks/CharacterControl_Mock/Scripts/CharacterControl_Mock.asmdef
KillChordUnity/Assets/DevelopProducts/Mocks/MusicBattle_Mock/Scripts/MusicBattle_Mock.asmdef
KillChordUnity/Assets/DevelopProducts/Mocks/MusicSyncMock/Scripts/MusicSync_Mock.asmdef
KillChordUnity/Assets/DevelopProducts/Mocks/TPS_Mock/Scripts/TPS_Mock.asmdef
KillChordUnity/Assets/DevelopProducts/Research/Achievement/Scripts/DevelopProducts-Achievement.asmdef
KillChordUnity/Assets/DevelopProducts/Research/AnimationControl/Scripts/DevelopProducts-AnimationControl.asmdef
KillChordUnity/Assets/DevelopProducts/Research/BindingSystem/Scripts/DevelopProducts-BindingSystem.asmdef
KillChordUnity/Assets/DevelopProducts/Research/EquipmentBGM/Scripts/DevelopProduct-EquipmentBGM.asmdef
KillChordUnity/Assets/DevelopProducts/Research/Pause/Scripts/DevelopProducts-Pause.asmdef
KillChordUnity/Assets/DevelopProducts/Research/RenderingExtension/Scripts/DevelopProducts-RenderingExtension.asmdef
KillChordUnity/Assets/DevelopProducts/Research/SaveSystem/Scripts/DevelopProducts-SaveSystem.asmdef
KillChordUnity/Assets/DevelopProducts/Research/SkillTree/Scripts/DevelopProducts-SkillTree.asmdef
KillChordUnity/Assets/DevelopProducts/Research/SpringBone/Scripts/SpringBone.asmdef
KillChordUnity/Assets/DevelopProducts/Research/ToonShader/Scripts/DevelopProducts-ToonShader.asmdef
KillChordUnity/Assets/DevelopProducts/Research/ToonShader/Scripts/Editor/DevelopProducts-ToonShader.Editor.asmdef
KillChordUnity/Assets/DevelopProducts/TicketSystem/Scripts/DevelopProducts-TicketSystem.asmdef
KillChordUnity/Assets/DevelopProducts/Utility/Scripts/DevelopProductsUtility.asmdef
KillChordUnity/Assets/Editor/AIDebugPlay/KillChord.Editor.AIDebugPlay.asmdef
KillChordUnity/Assets/Editor/ProjectSetup/KillChord.Editor.ProjectSetup.asmdef
KillChordUnity/Assets/Editor/Scripts/KillChord.Editor.asmdef
KillChordUnity/Assets/Scripts/DebugWorld/Develop/KillChord.Develop.asmdef
KillChordUnity/Assets/Scripts/DebugWorld/KillChord.DebugWorld.asmdef
KillChordUnity/Assets/Scripts/Demo/KillChord.Demo.asmdef
KillChordUnity/Assets/Scripts/Runtime/0.Utility/KillChord.Utility.asmdef
KillChordUnity/Assets/Scripts/Runtime/1.Domain/KillChord.Domain.asmdef
KillChordUnity/Assets/Scripts/Runtime/2.Application/KillChord.Application.asmdef
KillChordUnity/Assets/Scripts/Runtime/3.Adaptor/KillChord.Adaptor.asmdef
KillChordUnity/Assets/Scripts/Runtime/4.View/KillChord.View.asmdef
KillChordUnity/Assets/Scripts/Runtime/5.InfraStructure/KillChord.InfraStructure.asmdef
KillChordUnity/Assets/Scripts/Runtime/6.Composition/KillChord.Composition.asmdef
KillChordUnity/Assets/Scripts/Shaders/SilToon/Editor/DevelopProducts-SilToon.Editor.asmdef
KillChordUnity/Assets/Scripts/Shaders/SilToon/Runtime/DevelopProducts-SilToon.asmdef
KillChordUnity/Assets/Scripts/SymphonyFramework/SymphonyFramework.Enum.asmdef
KillChordUnity/Assets/Tests/EditMode/KillChord.Tests.EditMode.asmdef
KillChordUnity/Assets/Training/Scripts/Basics/KillChord.Training.Basics.asmdef
KillChordUnity/Assets/Training/Scripts/Capstone/0.Foundation/KillChord.Training.Capstone.Foundation.asmdef
KillChordUnity/Assets/Training/Scripts/Capstone/1.Domain/KillChord.Training.Capstone.Domain.asmdef
KillChordUnity/Assets/Training/Scripts/Capstone/2.Application/KillChord.Training.Capstone.Application.asmdef
KillChordUnity/Assets/Training/Scripts/Capstone/3.Adaptor/KillChord.Training.Capstone.Adaptor.asmdef
KillChordUnity/Assets/Training/Scripts/Capstone/4.View/KillChord.Training.Capstone.View.asmdef
KillChordUnity/Assets/Training/Scripts/Capstone/5.Infrastructure/KillChord.Training.Capstone.Infrastructure.asmdef
KillChordUnity/Assets/Training/Scripts/Capstone/6.Composition/KillChord.Training.Capstone.Composition.asmdef
KillChordUnity/Assets/Training/Scripts/Editor/KillChord.Training.Editor.asmdef
KillChordUnity/Assets/Training/Scripts/Sample/0.Utility/KillChord.Training.Sample.Utility.asmdef
KillChordUnity/Assets/Training/Scripts/Sample/1.Domain/KillChord.Training.Sample.Domain.asmdef
KillChordUnity/Assets/Training/Scripts/Sample/2.Application/KillChord.Training.Sample.Application.asmdef
KillChordUnity/Assets/Training/Scripts/Sample/3.Adaptor/KillChord.Training.Sample.Adaptor.asmdef
KillChordUnity/Assets/Training/Scripts/Sample/4.View/KillChord.Training.Sample.View.asmdef
KillChordUnity/Assets/Training/Scripts/Sample/5.InfraStructure/KillChord.Training.Sample.InfraStructure.asmdef
KillChordUnity/Assets/Training/Scripts/Sample/6.Composition/KillChord.Training.Sample.Composition.asmdef
KillChordUnity/Assets/Training/Scripts/Solutions/KillChord.Training.Solutions.asmdef
KillChordUnity/Assets/Training/Scripts/Tests/Capstone.EditMode/KillChord.Training.Capstone.Tests.EditMode.asmdef
KillChordUnity/Assets/Training/Scripts/Tests/Capstone.PlayMode/KillChord.Training.Capstone.Tests.PlayMode.asmdef
KillChordUnity/Assets/Training/Scripts/Tests/EditMode/KillChord.Training.Tests.EditMode.asmdef
KillChordUnity/Assets/Training/Scripts/Tests/PlayMode/KillChord.Training.Tests.PlayMode.asmdef
KillChordUnity/Assets/Training/Scripts/Work/Ch13_Guidelines/KillChord.Training.Work.Ch13.asmdef
```
