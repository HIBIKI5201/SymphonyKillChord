"""PRG-17 プログラマー実践⑤ Addressables・SourceDataProvider・パッケージ導入手順 動画素材を作る。"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
TOOLS = os.path.abspath(os.path.join(HERE, "..", "..", "tools"))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["blue"]
deck = SlideDeck(OUT, "実践⑤ Addressables・SDP", accent=ACC, strict=True)

# 1. title.png
deck.title_slide(
    "title.png",
    "Addressables・SDP・パッケージ運用",
    "PRG-17 / ストア同梱規約・SourceDataProvider・EventBus廃止",
    series="プログラマー実践⑤",
)

# 2. toc.png
deck.bullets_slide(
    "toc.png",
    "この動画の目次（4章構成）",
    [
        "1. Addressables 規約・SinfoniaAssetManager 実体・PAD 注意点",
        "2. SourceDataProvider の仕組みと参照方法",
        "3. 外部パッケージ導入手順と禁止・見送り基準",
        "4. Behavior Graph と EventBus 廃止 → R3 / ISignal 移行",
    ],
)

# 3. 17-1_addressables_groups.png
deck.table_slide(
    "17-1_addressables_groups.png",
    "Addressables グループ規約と検証ツール",
    ["項目", "ルール / グループ構成"],
    [
        ["グループ構成", "GameData.Shared / Release / Demo / Localization-*"],
        ["Default Local", "空のまま維持（GameDataVariantBuildSettings で切替）"],
        ["アドレス命名", "拡張子なしファイル名のみ（ / や \\ や重複は禁止）"],
        ["ビルド前検証", "AddressableKeyValidator / StoreBuildValidator が強制"],
    ],
    col_ratios=[0.24, 0.76],
)

# 4. 17-2_asset_manager_pad.png
deck.table_slide(
    "17-2_asset_manager_pad.png",
    "SinfoniaAssetManager の実体と Android PAD 注意点",
    ["項目", "実態・運用ルール"],
    [
        ["Drive 同期", "DriveImportSync（Tools/DriveImportSync/Sync Now）"],
        ["Package 共有", "DriveUploadPackageStrategy（.unitypackage 配布）"],
        ["自動ビルド", "GitHub Actions BuildAndRelease.yml"],
        ["Android PAD", "不使用！全グループ同梱・Split App Binary＝OFF"],
        ["出力・圧縮", ".aab は提出形式のみ / Remote Catalog無効・Local・LZ4"],
    ],
    col_ratios=[0.24, 0.76],
    note=("注意", "SinfoniaAssetManager は設計時の仮称であり、上記 3 ツールに分割実装済み"),
)

# 5. 17-3_framework_delegation.png
deck.bullets_slide(
    "17-3_framework_delegation.png",
    "2026-12-08 確定：Addressables ロード基盤の分担",
    [
        ("汎用ロード基盤は SymphonyFramework へ", "参照カウント・並行ロード合流・キャンセル対応をフレームワーク側へ吸収"),
        ("SKC 側は薄いアダプタのみ", "プロジェクト固有の複雑なローダーを重複実装しない"),
    ],
)

# 6. 17-4_sourcedataprovider.png
deck.table_slide(
    "17-4_sourcedataprovider.png",
    "SourceDataProvider の全体構成（プランナー連携）",
    ["コンポーネント", "役割・保存場所"],
    [
        ["DataID", "Editor 文字列 ＋ 実行時 _hashId を保持"],
        ["DataIDHasher", "CollectionKey + \":\" + id → Animator.StringToHash"],
        ["Settings", "ProjectSettings/SourceDataProviderSettings.asset"],
        ["CollisionDetector", "重複やハッシュ衝突を自動検出"],
        ["編集ウィンドウ", "Window/KillChord/PlannerMasterDataWindow"],
    ],
    col_ratios=[0.28, 0.72],
)

# 7. 17-5_sdp_attributes_code.png
deck.compare_slide(
    "17-5_sdp_attributes_code.png",
    "OK / NG 比較：SDP 属性宣言と削除時の注意点",
    {
        "title": "OK：新属性で安全参照",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "[SourceDataCollection(\"...\")] ＋ DataID",
            "[SourceDataAddress] でドロップダウン選択",
            "アセット削除時は _dataAssetMappings も掃除",
        ],
    },
    {
        "title": "NG：旧属性・掃除忘れ",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "[RepositoryAddressSelector]（[Obsolete]）",
            "新規コードで旧属性を使用する",
            "アセット削除後に mapping を残したまま放置",
        ],
    },
)

# 8. 17-6_package_flow.png
deck.bullets_slide(
    "17-6_package_flow.png",
    "外部パッケージ導入 5 ステップ（勝手な導入禁止）",
    [
        ("① Discord でリンク共有", "プログラマーチャンネルに用途と候補 URL を投稿"),
        ("② リード PG & ディレクター承認", "技術的妥当性とライセンス（MIT 等）を確認"),
        ("③ プランナーが Notion 一覧に追記", "利用パッケージ台帳を常に最新に保つ"),
        ("④ リード PG が manifest.json へ追加", "develop マージ後に ⑤ 各自が Pull して適用"),
    ],
)

# 9. 17-7_package_criteria.png
deck.table_slide(
    "17-7_package_criteria.png",
    "パッケージ導入の見送り・禁止基準",
    ["基準", "具体例"],
    [
        ["ライセンス不備", "ライセンス不明・商用利用不可（GPL 等要注意）"],
        ["標準と重複", "R3 / UniTask / LitMotion / ZLinq / ZString / SF"],
        ["保守・肥大リスク", "長期間更新停止・過剰な依存・ビルドサイズ増"],
        ["フロー違反", "承認前に個別ブランチで独自追加"],
    ],
    col_ratios=[0.26, 0.74],
)

# 10. 17-8_behavior_graph.png
deck.compare_slide(
    "17-8_behavior_graph.png",
    "Behavior Graph の使いどころと Facade 設計",
    {
        "title": "OK：制御フローに専念",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "情報取得・条件判定・行動指示のみ記述",
            "Blackboard には View 層 Facade を設定",
            "実処理は Facade 経由で各層へ委譲",
        ],
    },
    {
        "title": "NG：計算直書き・密結合",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "ノード内にダメージや移動計算を直書き",
            "Domain / Application 層へ直接密結合",
            "テストや再利用ができなくなる",
        ],
    },
)

# 11. 17-9_eventbus_migration.png
deck.compare_slide(
    "17-9_eventbus_migration.png",
    "2026-12-08 確定：EventBus 廃止 → R3 / ISignal",
    {
        "title": "Before（廃止・禁止）",
        "color": COLORS["NG"],
        "bg": (253, 240, 232),
        "lines": [
            "静的 EventBus<T>.Publish(...)",
            "グローバル状態で依存関係が不透明",
            "EditMode テストで購読が残留しやすい",
        ],
    },
    {
        "title": "After（新標準）",
        "color": COLORS["OK"],
        "bg": (235, 246, 240),
        "lines": [
            "継続的な状態購読 → R3 (RP / Subject)",
            "単発・疎結合イベント → ISignal ＋ in DTO",
            "依存が明示されテスト分離も容易",
        ],
    },
)

# 12. summary.png
deck.bullets_slide(
    "summary.png",
    "まとめ：アセット・データ・パッケージ運用の 4 原則",
    [
        "1. Addressables はストア同梱・PAD 不使用・拡張子なし一意キー",
        "2. SourceDataProvider は [SourceDataAddress] ＋ DataID で安全参照",
        "3. 外部パッケージは 5 ステップの承認フローを厳守",
        "4. Behavior Graph は Facade 経由、EventBus は廃止し R3 / ISignal",
    ],
)

# 13. credit.png
deck.credit_slide("credit.png")
deck.verify_all()
