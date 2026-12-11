"""動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
sys.path.insert(0, os.path.abspath(os.path.join(HERE, "..", "..", "tools")))

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["purple"]
deck = SlideDeck(OUT, "第7章 Composition と初期化", accent=ACC, strict=True)

deck.title_slide("title.png", "第7章 Composition と初期化", "初期化の順番を自分で決める")

deck.bullets_slide(
    "why_manage.png",
    "なぜ初期化を自分で管理するのか",
    [
        ("Awake・Start の順番は決まっていない", "別々の GameObject 同士では、どちらが先かわからない（第1章）"),
        ("モジュールは何十個もある", "それぞれが Start で準備を始めると、まだ準備できていない相手を使ってしまう"),
        ("そこで Composition 層が決める", "初期化の順番とフェーズを決めて、まとめて実行する"),
    ],
)

deck.code_slide(
    "initializer_code.png",
    "Initializer の形",
    [
        "public class InGameMissionInitializer",
        "    : InGameInitializationModuleBase",
        "{",
        "    public override int Order => 600;",
        "",
        "    public override async Awaitable<bool>",
        "        ResourceLoadAsync(CancellationToken token) { ... }",
        "    public override bool Build() { ... }",
        "    public override bool Ready() { ... }",
        "    public override void Shutdown() { ... }",
        "}",
    ],
    notes=[
        ("InGame…ModuleBase", "バトルのシーン"),
        ("OutGame…ModuleBase", "ホームなどのシーン"),
        ("Persistent…ModuleBase", "ずっと残るもの（セーブ・サウンドなど）"),
    ],
    hl={3},
)

deck.table_slide(
    "phases.png",
    "4つのフェーズ",
    ["フェーズ", "やること"],
    [
        ["Init()", "自分の中だけで済む準備"],
        ["ResourceLoadAsync(token)", "アセットの読み込みなど、待ちが発生する準備"],
        ["Build()", "ピュアクラスを new して組み立て、ServiceLocator に登録する"],
        ["Ready()", "他のモジュールを取得して、つなぎ込む"],
    ],
    col_ratios=[0.35, 0.65],
    note=("全員が1つのフェーズを終えてから次へ", "false を返すと先のフェーズは実行されない。Shutdown は登録順の逆順"),
)

deck.table_slide(
    "order.png",
    "Order: 小さいほど先に実行される",
    ["Order", "Initializer"],
    [
        ["10", "SavedataSystemInitializer"],
        ["40", "CameraInitializer"],
        ["50", "InputComposition"],
        ["200", "MusicSyncInitializer"],
        ["450", "SkillInitializer"],
        ["600", "InGameMissionInitializer"],
    ],
    col_ratios=[0.2, 0.8],
)

deck.code_slide(
    "container_code.png",
    "Container と ServiceLocator",
    [
        "// Build: 自分のサービスをまとめて登録する",
        "_moduleContainer = new MissionModuleContainer(",
        "    missionRuntimeService, missionEventController);",
        "ServiceLocator.RegisterInstance(_moduleContainer);",
        "",
        "// Ready: 他のモジュールのサービスを取得する",
        "PlayerModuleContainer player =",
        "    ServiceLocator.GetInstance<PlayerModuleContainer>();",
        "if (!ServiceLocator.TryGetInstance(",
        "    out TargetSystemController target)) { ... }",
        "",
        "// Shutdown: 登録を外す",
        "ServiceLocator.UnregisterInstance<MissionModuleContainer>();",
    ],
    notes=[
        ("必須の依存", "GetInstance で取る"),
        ("無くてもよい依存", "TryGetInstance で取る（CG-056）"),
        ("Composition に書かないこと", "ゲームのルールや UI の計算（CG-059）", COLORS["NG"]),
    ],
)

deck.compare_slide(
    "summary.png",
    "まとめ と 演習",
    {"title": "この章のまとめ", "color": ACC, "bg": (240, 234, 250), "lines": [
        "Init → ResourceLoadAsync → Build → Ready",
        "Build で登録、Ready で取得",
        "Order の小さい順に実行、Shutdown は逆順",
        "Composition はつなぐことに専念する",
    ]},
    {"title": "演習: Initializer を読む", "color": COLORS["PU"], "bg": (253, 240, 232), "lines": [
        "InGameMissionInitializer.cs を開く",
        "Order の値は？",
        "Build で登録しているものは？",
        "Ready で GetInstance しているものを2つ",
        "Shutdown で外しているものは？",
    ]},
)

deck.credit_slide()
deck.verify_all()
