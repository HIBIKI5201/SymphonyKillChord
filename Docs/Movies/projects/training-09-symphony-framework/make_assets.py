"""動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
sys.path.insert(0, os.path.abspath(os.path.join(HERE, "..", "..", "tools")))

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["green"]
deck = SlideDeck(OUT, "第9章 SymphonyFramework", accent=ACC, strict=True)

deck.title_slide("title.png", "第9章 SymphonyFramework", "何度も作る仕組みを、同じ使い方で")

deck.bullets_slide(
    "what.png",
    "SymphonyFramework とは",
    [
        ("自作のフレームワーク", "Unity のゲームで何度も作る仕組みを、同じ使い方で扱えるようにまとめたもの"),
        ("自動で初期化される", "最初のシーンより前に動くので、起動シーンや Manager プレハブがいらない"),
        ("必要な機能から使い始められる", "対応は Unity 6 以降"),
    ],
)

deck.table_slide(
    "features.png",
    "できること",
    ["やりたいこと", "機能"],
    [
        ["シーンを非同期で読み込み、管理したい", "Scene Loader"],
        ["シーンをまたいでサービスを共有したい", "Service Locator"],
        ["データ型ごとに保存・読み込みしたい", "Save Data System"],
        ["再生元と音量をまとめたい", "Audio Manager"],
        ["ゲーム全体を止めたい", "Pause Manager"],
        ["状態・FPS・ログを見たい", "Debug"],
        ["Scene・Tag などを enum にしたい", "Auto Enum Generator"],
    ],
    col_ratios=[0.6, 0.4],
)

deck.code_slide(
    "service_locator.png",
    "Service Locator",
    [
        "// 登録する（Composition の Build で）",
        "ServiceLocator.RegisterInstance(_moduleContainer);",
        "",
        "// 取り出す（Composition の Ready で）",
        "PlayerModuleContainer player =",
        "    ServiceLocator.GetInstance<PlayerModuleContainer>();",
        "",
        "// 外す（Shutdown で）",
        "ServiceLocator.UnregisterInstance<MissionModuleContainer>();",
    ],
    notes=[
        ("型をキーにする", "型で登録し、型で取り出す"),
        ("呼ぶのは Composition", "ピュアクラスにはコンストラクタで渡す", COLORS["PU"]),
    ],
)

deck.code_slide(
    "scene_and_save.png",
    "Scene Loader と Save Data System",
    [
        "var request = new SceneLoadRequest(\"Game\", priority: 10);",
        "bool succeeded = await SceneLoader.LoadSceneAsync(",
        "    request, progress, mode: LoadSceneMode.Additive,",
        "    token: destroyCancellationToken);",
        "",
        "[Serializable]",
        "public sealed class PlayerData : SaveDataContent",
        "{",
        "    public int Gold;",
        "}",
        "PlayerData data = await SaveStore.LoadAsync<PlayerData>();",
        "data.Gold += 100;",
        "await SaveStore.SaveAsync<PlayerData>();",
    ],
    notes=[
        ("シーン名は enum で", "SceneListEnum を使うと打ち間違えない"),
        ("保存するのは SaveDataContent", "継承したクラスを作る"),
        ("Get<T>() は読み込まない", "先に LoadAsync が必要", COLORS["NG"]),
    ],
)

deck.code_slide(
    "pause.png",
    "Pause Manager",
    [
        "PauseManager.Pause = true;  // ゲーム全体を止める",
        "",
        "// ポーズ中の時間を除いて1秒待つ",
        "await PauseManager.PausableWaitForSecondAsync(",
        "    1.0f, destroyCancellationToken);",
    ],
    notes=[
        ("Time.timeScale を直接いじらない", "Pause Manager を通す"),
        ("待機やトゥイーンも止まる", "まとめてポーズに追従する", COLORS["OK"]),
    ],
)

deck.compare_slide(
    "summary.png",
    "まとめ と 演習",
    {"title": "この章のまとめ", "color": ACC, "bg": (232, 245, 240), "lines": [
        "自動で初期化される自作フレームワーク",
        "Service Locator は主に Composition で呼ぶ",
        "Save Data は LoadAsync してから Get",
        "ポーズは Pause Manager を通す",
        "詳しくは Documentation~/Modules/",
    ]},
    {"title": "演習: シーンをまたいで共有", "color": COLORS["PU"], "bg": (253, 240, 232), "lines": [
        "Samples の Service Locator を動かす",
        "ScoreService を作ってシーン A で登録",
        "シーン B を Additive で読み込む",
        "シーン B で取り出して Score をログに出す",
    ]},
)

deck.credit_slide()
deck.verify_all()
