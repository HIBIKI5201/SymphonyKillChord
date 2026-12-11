"""動画素材（assets/ のスライド画像）を作る。使い方: python make_assets.py [出力先]（既定は assets/）"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "assets")
sys.path.insert(0, os.path.abspath(os.path.join(HERE, "..", "..", "tools")))

from slide_kit import ACCENTS, COLORS, SlideDeck  # noqa: E402

ACC = ACCENTS["orange"]
deck = SlideDeck(OUT, "第6章 コンボHUD", accent=ACC, strict=True)

deck.title_slide("title.png", "第6章 1つの機能を縦に追う", "コンボ数が画面に出るまで")

deck.table_slide(
    "flow_table.png",
    "コンボ数が画面に出るまでの流れ",
    ["順", "クラス", "レイヤー", "やること"],
    [
        ["1", "MissionProgress", "Domain", "コンボ数（ComboCount）を記録する"],
        ["2", "MissionProgressRecorderController", "Adaptor", "記録を更新し、Presenter を呼ぶ"],
        ["3", "ComboHudPresenter", "Adaptor", "ComboDTO に包んで ViewModel へ渡す"],
        ["4", "ComboHudViewModel", "View", "ReactiveProperty<int> を更新する"],
        ["5", "ComboHudView", "View", "数字を出して揺らす"],
        ["―", "InGameMissionInitializer", "Composition", "3〜5 を作ってつなぐ"],
    ],
    col_ratios=[0.06, 0.4, 0.16, 0.38],
)

deck.code_slide(
    "domain_code.png",
    "Domain: MissionProgress が記録する",
    [
        "public class MissionProgress",
        "{",
        "    public ComboCount ComboCount => _comboCount;",
        "",
        "    public void IncrementCombo() { ... }",
        "    public void ResetCombo() { ... }",
        "}",
    ],
    notes=[
        ("ミッション中の記録", "経過時間・撃破数・被ダメージ・コンボ数"),
        ("表示のことは出てこない", "画面が変わっても触らない", COLORS["OK"]),
    ],
    source_path="Assets/Scripts/Runtime/1.Domain/InGame/Mission/（要約）",
)

deck.code_slide(
    "adaptor_code.png",
    "Adaptor: Controller と Presenter が伝える",
    [
        "// MissionProgressRecorderController",
        "private void HandleRhythmTimedOutHandler()",
        "{",
        "    _missionProgress.ResetCombo();",
        "    _comboHudPresenter.Present(",
        "        _missionProgress.ComboCount.Value);",
        "}",
        "",
        "// ComboHudPresenter",
        "public void Present(int comboCount)",
        "{",
        "    var dto = new ComboDTO(comboCount);",
        "    _comboHudViewModel.Apply(dto);",
        "}",
    ],
    notes=[
        ("Controller", "リズム入力が途絶えたらコンボを破棄して伝える"),
        ("Presenter", "数を DTO に包んで渡すだけ"),
        ("知っているのは interface だけ", "IComboHudViewModel（Adaptor 層）", COLORS["OK"]),
    ],
)

deck.code_slide(
    "view_code.png",
    "View: ViewModel と View が表示する",
    [
        "// ComboHudViewModel",
        "public ReactiveProperty<int> ComboCount { get; } = new(0);",
        "public void Apply(in ComboDTO dto)",
        "{",
        "    ComboCount.Value = dto.ComboCount;",
        "}",
        "",
        "// ComboHudView（MonoBehaviour）",
        "_comboDisposable = _comboHudViewModel.ComboCount",
        "    .Subscribe(comboCount =>",
        "    {",
        "        _comboRoot.SetActive(comboCount >= comboVisibleCount);",
        "        _comboText.SetText(\"{0}\", comboCount);",
        "        _handle = LSequence.Create()...Run();",
        "    });",
    ],
    notes=[
        ("ViewModel", "受け取った値を ReactiveProperty に入れるだけ"),
        ("View", "Subscribe して数字を出し、揺らす"),
        ("演出は LitMotion", "トゥイーンは手書きしない（CG-062）"),
    ],
)

deck.code_slide(
    "composition_code.png",
    "Composition: InGameMissionInitializer がつなぐ",
    [
        "ComboHudViewModel comboHudViewModel",
        "    = new ComboHudViewModel();",
        "_comboHudPresenter",
        "    = new ComboHudPresenter(comboHudViewModel);",
        "",
        "_comboHudView.Initialize(",
        "    comboHudViewModel, _comboVisibleCount);",
    ],
    notes=[
        ("new して渡す", "ViewModel・Presenter を作り、View を初期化する"),
        ("View は SerializeField で受け取る", "FindObjectsByType で探さない（CG-071）", COLORS["NG"]),
    ],
)

deck.table_slide(
    "benefits.png",
    "何がうれしいのか",
    ["やりたいこと", "触るファイル"],
    [
        ["数字の揺れ方を変える", "ComboHudView だけ"],
        ["コンボが途切れる条件を変える", "Controller や Domain だけ（画面は触らない）"],
        ["一定数になるまで隠す、の数を変える", "Initializer のインスペクター"],
        ["コンボのルールをテストする", "MissionProgress を new してメソッドを呼ぶだけ"],
    ],
    col_ratios=[0.45, 0.55],
)

deck.compare_slide(
    "summary.png",
    "まとめ と 演習",
    {"title": "この章のまとめ", "color": ACC, "bg": (253, 240, 232), "lines": [
        "Domain が記録し、Adaptor が伝え、View が表示する",
        "Presenter は View 層のクラスを知らない",
        "View は ReactiveProperty を Subscribe する",
        "Composition が new してつなぐ",
    ]},
    {"title": "演習: 最大コンボも出すなら", "color": COLORS["MB"], "bg": (235, 242, 252), "lines": [
        "ComboDTO に何を足す？",
        "ViewModel に何を足す？",
        "Present の引数はどう変える？",
        "ComboHudView に何を足す？",
        "触らなくてよいレイヤーは？",
    ]},
)

deck.credit_slide()
deck.verify_all()
