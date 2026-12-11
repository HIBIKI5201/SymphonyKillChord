"""動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
sys.path.insert(0, os.path.abspath(os.path.join(HERE, "..", "..", "tools")))

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["purple"]
deck = SlideDeck(OUT, "第12章 総合演習", accent=ACC, strict=True)

deck.title_slide("title.png", "第12章 総合演習", "最大コンボを全レイヤーに足す")

deck.bullets_slide(
    "goal.png",
    "お題: 最大コンボの表示",
    [
        ("コンボ数の下に「MAX 12」", "バトル中に最大コンボが出る"),
        ("コンボが途切れても消えない", "最大コンボは残り続ける"),
        ("既存の動きは変えない", "一定数まで隠す・揺れる演出はそのまま"),
        ("コンパイルエラーが無く、Play を1回通す", "バトルのシーンで確かめる"),
    ],
    lead="ブランチ: feature/training/max-combo/<自分の名前>（develop へはマージしない）",
)

deck.table_slide(
    "steps.png",
    "進め方",
    ["手順", "やること", "参考"],
    [
        ["1", "研修用ブランチを作り、空のまま push する", "第11章"],
        ["2", "Domain: MissionProgress.MaxCombo を読む", "第6章"],
        ["3〜5", "Adaptor: ComboDTO・Present・呼び出し元を直す", "第4・6章"],
        ["6", "View: ComboHudViewModel に ReactiveProperty を足す", "第4章"],
        ["7", "View: ComboHudView にテキストと購読を足す", "第1・6章"],
        ["8", "シーン: テキストを置き、インスペクターで割り当てる", "第1章"],
        ["9〜10", "規約を自分でチェックし、PR を出す", "第10・11章"],
    ],
    col_ratios=[0.1, 0.72, 0.18],
)

deck.bullets_slide(
    "checklist.png",
    "PR を出す前の自己チェック",
    [
        "ComboHudPresenter が View 層の型を参照していない",
        "DTO を in で受け取っている",
        "新しいフィールドに SerializeField と Tooltip が付いている",
        "新しいメソッド・プロパティに <summary> が付いている",
        "FindObjectsByType や Camera.main を使っていない",
        "OnDestroy で購読を解除している",
        "PR 本文の「確認済み」は、本当に確認したことだけ",
    ],
)

deck.compare_slide(
    "advanced.png",
    "発展課題 と レビューを受けたら",
    {"title": "発展課題（余裕があれば）", "color": ACC, "bg": (240, 234, 250), "lines": [
        "最大コンボ更新の瞬間に色を変える（LitMotion）",
        "ComboCount の EditMode テストを書く",
        "他の機能のクラスをレイヤーごとに書き出す",
    ]},
    {"title": "レビューを受けたら", "color": COLORS["PU"], "bg": (253, 240, 232), "lines": [
        "直したか、直さない理由を返信する",
        "わからない指摘は聞き返す",
        "規約の番号をメモしておく",
    ]},
)

deck.credit_slide()
deck.verify_all()
