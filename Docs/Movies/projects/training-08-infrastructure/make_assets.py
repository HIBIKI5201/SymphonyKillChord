"""動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
sys.path.insert(0, os.path.abspath(os.path.join(HERE, "..", "..", "tools")))

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["teal"]
deck = SlideDeck(OUT, "第8章 InfraStructure", accent=ACC, strict=True)

deck.title_slide("title.png", "第8章 データの入口: InfraStructure", "ScriptableObject と Repository")

deck.table_slide(
    "asset_domain.png",
    "Asset と Domain の対応（ミッションのクリア条件）",
    ["レイヤー", "型", "役割"],
    [
        ["Domain", "IMissionClearCondition / ElapsedTimeClearCondition", "条件の判定ルール"],
        ["InfraStructure", "MissionClearConditionAssetBase / ElapsedTimeClearConditionAsset", "インスペクターで条件を入力する"],
    ],
    col_ratios=[0.17, 0.55, 0.28],
    note=("ScriptableObject は InfraStructure 層に置く", "Domain の型は ScriptableObject を知らない"),
)

deck.code_slide(
    "asset_code.png",
    "Asset は Create() で Domain の型に変換する",
    [
        "[Serializable]",
        "public class ElapsedTimeClearConditionAsset",
        "    : MissionClearConditionAssetBase",
        "{",
        "    public override IMissionClearCondition Create(...)",
        "    {",
        "        return new ElapsedTimeClearCondition(",
        "            _requiredElapsedTime);",
        "    }",
        "",
        "    [SerializeField, Tooltip(\"この秒数間生存するとクリア。\")]",
        "    private float _requiredElapsedTime;",
        "}",
    ],
    notes=[
        ("プランナーが入力する", "インスペクターで秒数を入れる"),
        ("ゲームは Domain の型で使う", "Create() で ElapsedTimeClearCondition を作る"),
    ],
    hl={4, 6},
)

deck.code_slide(
    "subclass_selector.png",
    "種類が増えていくデータ",
    [
        "[SerializeReference, SubclassSelector,",
        " Tooltip(\"ミッション失敗となる条件。\")]",
        "private MissionFailConditionAssetBase _failCondition;",
        "",
        "[SerializeReference, SubclassSelector,",
        " Tooltip(\"追加の達成目標。\")]",
        "private List<MissionEvaluationConditionAssetBase>",
        "    _evaluationConditions = new();",
    ],
    notes=[
        ("1. 抽象基底クラス", "XxxAssetBase に abstract Create() を持たせる"),
        ("2. 種類ごとに派生クラス", "全ウェーブ撃破・一定時間生存など"),
        ("3. 使う側に属性を付ける", "インスペクターのドロップダウンで選べる"),
    ],
)

deck.code_slide(
    "repository.png",
    "Repository: どこから取ってくるかを隠す",
    [
        "// 2.Application: 約束",
        "public interface IMissionPreviewProvider",
        "{",
        "    bool TryGetPreview(MissionId missionId, ...);",
        "}",
        "",
        "// 5.InfraStructure: 実装",
        "public sealed class MissionDefinitionRepository",
        "    : ScriptableObjectRepositoryBase<...>,",
        "      IMissionPreviewProvider",
        "{ ... }",
    ],
    notes=[
        ("抽象は Application 層", "interface だけを置く"),
        ("実装は InfraStructure 層", "ScriptableObject から読む"),
        ("Composition が注入する", "置き場所が変わっても Application は書き換えない", COLORS["OK"]),
    ],
)

deck.bullets_slide(
    "rules.png",
    "ScriptableObject のルール",
    [
        ("外からは読み取り専用", "値は SerializeField でだけ変えられるようにする（CG-070）"),
        ("Domain に渡すデータは Asset", "InfraStructure 層に置く"),
        ("View だけで使う設定は Config", "View 層に置く"),
        ("プランナーのマスターデータ", "登録方法は Planner Master Data の資料を見る"),
    ],
)

deck.compare_slide(
    "summary.png",
    "まとめ と 演習",
    {"title": "この章のまとめ", "color": ACC, "bg": (230, 244, 250), "lines": [
        "ScriptableObject は InfraStructure に置く",
        "Asset は Create() で Domain の型を作る",
        "種類が増えるデータは SubclassSelector",
        "Repository の抽象は Application、実装は InfraStructure",
    ]},
    {"title": "演習: 条件の Asset を探す", "color": COLORS["PU"], "bg": (253, 240, 232), "lines": [
        "5.InfraStructure/InGame/Mission/ を開く",
        "MissionClearConditionAssetBase の派生を3つ探す",
        "それぞれ Create() で作る Domain の型を書き出す",
    ]},
)

deck.credit_slide()
deck.verify_all()
