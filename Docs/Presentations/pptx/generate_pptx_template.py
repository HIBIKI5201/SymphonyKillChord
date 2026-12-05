"""Symphony Kill Chord 公式 PowerPoint テンプレート (.pptx) を生成する。

`Docs/Presentations/design-tokens.json` のカラー・タイポグラフィ定義と
`Docs/Presentations/assets/key_visual.jpg` を参照し、G-Lab 成果発表・審査会 LT と
同じデザイン言語の編集可能テンプレート（全 12 レイアウト）を生成する。

使い方:
    python Docs/Presentations/pptx/generate_pptx_template.py
"""
import json
import os
from pptx import Presentation
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE
from pptx.enum.text import MSO_ANCHOR, PP_ALIGN
from pptx.oxml.ns import qn
from pptx.oxml.xmlchemy import OxmlElement
from pptx.util import Inches, Pt

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PRES_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, ".."))
TOKENS_PATH = os.path.join(PRES_ROOT, "design-tokens.json")
KV_PATH = os.path.join(PRES_ROOT, "assets", "key_visual.jpg")
OUT_PATH = os.path.join(SCRIPT_DIR, "SKC_Presentation_Template.pptx")

TOKENS = json.load(open(TOKENS_PATH, encoding="utf-8"))
FONT_NAME = TOKENS["typography"]["fontFamily"]

W_PX = 1280.0
H_PX = 720.0
W_IN = 13.333333
H_IN = 7.5
TOTAL_SLIDES = 12


def px(v: float):
    """1280x720 キャンバス上のピクセルを PowerPoint Inches へ変換する。"""
    return Inches(v * W_IN / W_PX)


def pt(px_size: float):
    """1280x720 上の CSS px を PowerPoint pt（72/96 倍）へ変換する。"""
    return Pt(px_size * 0.75)


def rgb(hex_str: str) -> RGBColor:
    h = hex_str.lstrip("#")
    return RGBColor(int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16))


C_BG = rgb(TOKENS["colors"]["bg"])
C_PANEL = rgb(TOKENS["colors"]["panel"])
C_PANEL2 = rgb(TOKENS["colors"]["panel2"])
C_LINE = rgb(TOKENS["colors"]["line"])
C_TEXT = rgb(TOKENS["colors"]["text"])
C_BODY = rgb(TOKENS["colors"]["body"])
C_MUTED = rgb(TOKENS["colors"]["muted"])
C_WHITE = rgb(TOKENS["colors"]["white"])
C_LOGO_BG = rgb(TOKENS["colors"]["logoBoxBg"])

ACCENTS = {k: rgb(v) for k, v in TOKENS["colors"]["accents"].items()}


def mix_rgb(c1: RGBColor, c2: RGBColor, t: float) -> RGBColor:
    return RGBColor(
        int(round(c1[0] + (c2[0] - c1[0]) * t)),
        int(round(c1[1] + (c2[1] - c1[1]) * t)),
        int(round(c1[2] + (c2[2] - c1[2]) * t)),
    )


def set_shape_alpha(shape, alpha_pct: int):
    """塗りつぶし透明度を設定する（alpha_pct: 0=完全透明, 100=不透明）。"""
    spPr = shape._element.spPr
    solidFill = spPr.find(qn("a:solidFill"))
    if solidFill is None:
        return
    srgbClr = solidFill.find(qn("a:srgbClr"))
    if srgbClr is None:
        return
    for old in list(srgbClr.findall(qn("a:alpha"))):
        srgbClr.remove(old)
    alpha = OxmlElement("a:alpha")
    alpha.set("val", str(int(alpha_pct * 1000)))
    srgbClr.append(alpha)


def set_slide_bg(slide, color: RGBColor = C_BG):
    bg = slide.background
    fill = bg.fill
    fill.solid()
    fill.fore_color.rgb = color


def add_rect(slide, x, y, w, h, fill=None, line=None, line_w=1.0, rounded=False, radius=0.08, alpha=None):
    shape_type = MSO_SHAPE.ROUNDED_RECTANGLE if rounded else MSO_SHAPE.RECTANGLE
    sh = slide.shapes.add_shape(shape_type, px(x), px(y), px(w), px(h))
    if rounded:
        sh.adjustments[0] = radius
    if fill is not None:
        sh.fill.solid()
        sh.fill.fore_color.rgb = fill
        if alpha is not None:
            set_shape_alpha(sh, alpha)
    else:
        sh.fill.background()
    if line is not None:
        sh.line.color.rgb = line
        sh.line.width = Pt(line_w)
    else:
        sh.line.fill.background()
    return sh


def add_oval(slide, x, y, w, h, fill=None, line=None, line_w=1.0):
    sh = slide.shapes.add_shape(MSO_SHAPE.OVAL, px(x), px(y), px(w), px(h))
    if fill is not None:
        sh.fill.solid()
        sh.fill.fore_color.rgb = fill
    else:
        sh.fill.background()
    if line is not None:
        sh.line.color.rgb = line
        sh.line.width = Pt(line_w)
    else:
        sh.line.fill.background()
    return sh


def set_run_font(run, size_px, color=C_TEXT, bold=False):
    run.font.name = FONT_NAME
    run.font.size = pt(size_px)
    run.font.bold = bold
    run.font.color.rgb = color
    # 東アジア言語フォント（日本語）も明示設定
    rPr = run._r.get_or_add_rPr()
    for tag in ("a:ea", "a:cs"):
        el = rPr.find(qn(tag))
        if el is None:
            el = OxmlElement(tag)
            rPr.append(el)
        el.set("typeface", FONT_NAME)


def add_textbox(
    slide, x, y, w, h, text, size_px=18, color=C_TEXT, bold=False,
    align=PP_ALIGN.LEFT, valign=MSO_ANCHOR.TOP, line_spacing=1.25
):
    tb = slide.shapes.add_textbox(px(x), px(y), px(w), px(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.vertical_anchor = valign
    tf.margin_left = px(2)
    tf.margin_right = px(2)
    tf.margin_top = px(2)
    tf.margin_bottom = px(2)
    lines = text.split("\n")
    for idx, line_str in enumerate(lines):
        p = tf.paragraphs[0] if idx == 0 else tf.add_paragraph()
        p.alignment = align
        p.line_spacing = line_spacing
        r = p.add_run()
        r.text = line_str
        set_run_font(r, size_px, color=color, bold=bold)
    return tb


def add_notes(slide, text: str):
    notes = slide.notes_slide
    notes.notes_text_frame.text = text


def add_stage_chrome(slide, section: str, accent: RGBColor, page_no: int, show_foot: bool = True):
    """背景・縦格子アクセント・下部フッター帯（拍ドット・節名・進捗バー・ページ番号）を描画。"""
    set_slide_bg(slide, C_BG)
    # 控えめな上部アクセントライン
    add_rect(slide, 0, 0, W_PX, 4, fill=accent)
    # 右上・左下の淡いグロー風バー（装飾）
    add_rect(slide, 0, 4, 340, 2, fill=mix_rgb(C_BG, accent, 0.35))
    if not show_foot:
        return

    fy = 682
    # 拍ドット
    add_oval(slide, 56, fy + 6, 9, 9, fill=accent)
    # セクション名
    add_textbox(slide, 76, fy, 180, 22, section, size_px=13, color=C_MUTED, bold=True)
    # 進捗バー
    bar_x, bar_w = 240, 910
    add_rect(slide, bar_x, fy + 9, bar_w, 3, fill=rgb("#262834"), rounded=True, radius=0.5)
    prog_w = max(24, bar_w * (page_no / TOTAL_SLIDES))
    add_rect(slide, bar_x, fy + 9, prog_w, 3, fill=accent, rounded=True, radius=0.5)
    # ページ番号
    add_textbox(
        slide, 1160, fy, 64, 22, f"{page_no} / {TOTAL_SLIDES}",
        size_px=13, color=C_MUTED, align=PP_ALIGN.RIGHT,
    )


def add_header(slide, chip_text: str, heading: str, accent: RGBColor):
    """共通ヘッダー（チップ＋アクセントバー＋1メッセージ見出し＋下線）。"""
    add_rect(slide, 56, 48, 18, 3, fill=accent, rounded=True, radius=0.5)
    add_textbox(slide, 82, 38, 600, 24, chip_text, size_px=15, color=accent, bold=True)
    add_textbox(slide, 56, 62, 1168, 52, heading, size_px=38, color=C_TEXT, bold=True, line_spacing=1.15)
    add_rect(slide, 56, 120, 64, 4, fill=accent, rounded=True, radius=0.5)


def add_takeaway_pill(slide, text: str, accent: RGBColor, y: float = 612, strong: bool = False):
    col = ACCENTS["green"] if strong else accent
    fill = mix_rgb(C_BG, ACCENTS["green"], 0.14) if strong else rgb("#171922")
    border = mix_rgb(C_BG, col, 0.48) if strong else rgb("#2c3040")
    w = 940
    x = (W_PX - w) / 2
    add_rect(slide, x, y, w, 48, fill=fill, line=border, line_w=1.2, rounded=True, radius=0.45)
    add_oval(slide, x + 22, y + 19, 10, 10, fill=col)
    add_textbox(
        slide, x + 44, y + 8, w - 64, 34, text,
        size_px=22, color=ACCENTS["green"] if strong else C_TEXT, bold=True,
        valign=MSO_ANCHOR.MIDDLE,
    )


def add_case_card(slide, x, y, w, h, tag: str, title: str, lead: str, bullets: list, color: RGBColor, compact=False):
    fill = mix_rgb(C_PANEL2, color, 0.09)
    border = mix_rgb(C_BG, color, 0.40)
    add_rect(slide, x, y, w, h, fill=fill, line=border, line_w=1.25, rounded=True, radius=0.06)

    pad = 22 if compact else 26
    # タグピル
    tag_w = max(92, len(tag) * 14 + 28)
    tag_h = 26 if compact else 30
    add_rect(
        slide, x + pad, y + pad, tag_w, tag_h,
        fill=mix_rgb(C_BG, color, 0.18), line=mix_rgb(C_BG, color, 0.45),
        line_w=1.0, rounded=True, radius=0.45,
    )
    add_textbox(
        slide, x + pad, y + pad, tag_w, tag_h, tag,
        size_px=13 if compact else 14, color=color, bold=True,
        align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE,
    )

    cur_y = y + pad + tag_h + (10 if compact else 14)
    title_sz = 22 if compact else 26
    add_textbox(slide, x + pad, cur_y, w - pad * 2, 38, title, size_px=title_sz, color=C_TEXT, bold=True)
    cur_y += 38 if compact else 44

    if lead:
        lead_sz = 15 if compact else 17
        lead_h = 46 if compact else 58
        add_textbox(slide, x + pad, cur_y, w - pad * 2, lead_h, lead, size_px=lead_sz, color=C_BODY, line_spacing=1.35)
        cur_y += lead_h + (6 if compact else 10)

    if bullets:
        b_sz = 15 if compact else 17
        b_step = 28 if compact else 34
        for b in bullets:
            add_oval(slide, x + pad + 2, cur_y + 9, 7, 7, fill=color)
            add_textbox(slide, x + pad + 18, cur_y, w - pad * 2 - 18, b_step, b, size_px=b_sz, color=rgb("#dde0ea"))
            cur_y += b_step


def build_template():
    prs = Presentation()
    prs.slide_width = Inches(W_IN)
    prs.slide_height = Inches(H_IN)
    blank = prs.slide_layouts[6]

    # ------------------------------------------------------------
    # 01. 表紙（Cover）
    # ------------------------------------------------------------
    s1 = prs.slides.add_slide(blank)
    set_slide_bg(s1, C_BG)
    if os.path.isfile(KV_PATH):
        s1.shapes.add_picture(KV_PATH, px(0), px(0), width=px(W_PX), height=px(H_PX))
    # 下部グラデーション風オーバーレイ（2段半透明シェード）
    add_rect(s1, 0, 260, W_PX, 180, fill=C_BG, alpha=68)
    add_rect(s1, 0, 440, W_PX, 280, fill=C_BG, alpha=92)
    add_rect(s1, 0, 0, W_PX, 4, fill=ACCENTS["red"])

    add_rect(s1, 64, 424, 20, 4, fill=ACCENTS["red"], rounded=True, radius=0.5)
    add_textbox(s1, 94, 412, 500, 28, "イベント名・発表枠（例：G-Lab 成果発表 / LT）", size_px=16, color=ACCENTS["red"], bold=True)
    add_textbox(s1, 64, 446, 1152, 130, "発表タイトルをここに入力\n2行以内でインパクト重視", size_px=54, color=C_TEXT, bold=True, line_spacing=1.18)
    add_textbox(s1, 64, 586, 1152, 40, "サブタイトル・キャッチコピー（Symphony Kill Chord）", size_px=26, color=ACCENTS["cyan"], bold=True)
    add_textbox(s1, 64, 636, 1152, 30, "役職・発表者名（例：ディレクター 氏名）", size_px=18, color=C_MUTED)
    add_notes(s1, "【0:00〜0:25】こんにちは、〇〇です。今日は「発表タイトル」について、要点と具体例をお話しします。")

    # ------------------------------------------------------------
    # 02. セクション扉（Section Divider）
    # ------------------------------------------------------------
    s2 = prs.slides.add_slide(blank)
    add_stage_chrome(s2, "導入", ACCENTS["cyan"], 2)
    add_textbox(s2, 96, 130, 320, 165, "01", size_px=142, color=ACCENTS["cyan"], bold=True, line_spacing=1.0)
    # 波形装飾バー 24 本
    for i in range(24):
        bh = 14 + ((i * 37) % 30)
        bx = 96 + i * 12
        by = 340 - bh
        add_rect(s2, bx, by, 6, bh, fill=mix_rgb(C_BG, ACCENTS["cyan"], 0.72), rounded=True, radius=0.4)
    add_textbox(s2, 96, 368, 1088, 76, "セクションの大見出し", size_px=58, color=C_TEXT, bold=True)
    add_textbox(s2, 96, 452, 1088, 44, "このセクションで伝えること（1行サブタイトル）", size_px=26, color=C_MUTED)
    add_notes(s2, "【0:25〜0:30】セクション扉は5秒程度でリズムよく通過します。まず最初のテーマから見ていきます。")

    # ------------------------------------------------------------
    # 03. 作品紹介（Game / Product Intro）
    # ------------------------------------------------------------
    s3 = prs.slides.add_slide(blank)
    add_stage_chrome(s3, "導入", ACCENTS["cyan"], 3)
    add_header(s3, "導入", "音楽が、ゲームのルールそのもの", ACCENTS["cyan"])

    # 左カラム
    add_textbox(s3, 56, 160, 480, 30, "Symphony Kill Chord", size_px=20, color=ACCENTS["cyan"], bold=True)
    add_textbox(s3, 56, 194, 480, 48, "リズムアクション × TPS", size_px=34, color=C_TEXT, bold=True)
    add_textbox(s3, 56, 246, 480, 34, "独自のビートで爽快バトル", size_px=21, color=C_MUTED)

    pts = [
        ("音楽の拍に合わせて攻撃・回避", ACCENTS["green"]),
        ("撃つリズムで武器とスキルが変わる", ACCENTS["yellow"]),
        ("発表文脈に合わせた実績・特徴を1行", ACCENTS["red"]),
    ]
    for idx, (label, col) in enumerate(pts):
        py = 316 + idx * 78
        add_rect(s3, 56, py, 480, 62, fill=mix_rgb(C_PANEL2, col, 0.10), line=rgb("#262834"), line_w=1.0, rounded=True, radius=0.14)
        add_rect(s3, 56, py + 10, 6, 42, fill=col, rounded=True, radius=0.4)
        add_textbox(s3, 78, py + 14, 444, 34, label, size_px=21, color=C_TEXT, bold=True, valign=MSO_ANCHOR.MIDDLE)

    # 右カラム：動画・画像プレースホルダー
    add_rect(s3, 570, 162, 654, 462, fill=C_PANEL, line=rgb("#303444"), line_w=1.5, rounded=True, radius=0.05)
    add_textbox(
        s3, 600, 340, 594, 110,
        "ここに実機プレイ動画（.mp4）または\nゲーム画面スクリーンショットを配置\n（推奨 16:9 / 音消し自動ループ）",
        size_px=20, color=C_MUTED, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE,
    )
    add_notes(s3, "【0:30〜1:05】作品紹介レイアウト。左に3つの要点、右に実機プレイ動画または画面写真を配置します。")

    # ------------------------------------------------------------
    # 04. 数字ハイライト＋アジェンダ（Stats & Agenda）
    # ------------------------------------------------------------
    s4 = prs.slides.add_slide(blank)
    add_stage_chrome(s4, "導入", ACCENTS["cyan"], 4)
    add_header(s4, "導入", "数字で見る規模と、今日の4つの柱", ACCENTS["cyan"])

    stats = [
        ("57人", "4校・多学年の混成チーム", "ゲーム / 音楽 / マンガ / 声優", ACCENTS["cyan"]),
        ("25人", "全体の約44%が1年次", "イラスト・3D・企画・音で活躍", ACCENTS["green"]),
        ("1年間", "46回超の週次スプリント", "2025年秋〜TGS2026出展", ACCENTS["red"]),
    ]
    for i, (num, label, sub, col) in enumerate(stats):
        sx = 56 + i * 398
        add_rect(s4, sx, 174, 372, 280, fill=mix_rgb(C_PANEL2, col, 0.10), line=mix_rgb(C_BG, col, 0.40), line_w=1.25, rounded=True, radius=0.06)
        add_textbox(s4, sx + 16, 206, 340, 110, num, size_px=76, color=col, bold=True, align=PP_ALIGN.CENTER)
        add_textbox(s4, sx + 16, 332, 340, 34, label, size_px=19, color=C_BODY, bold=True, align=PP_ALIGN.CENTER)
        add_textbox(s4, sx + 16, 372, 340, 30, sub, size_px=15, color=C_MUTED, align=PP_ALIGN.CENTER)

    # 下部アジェンダバー
    add_rect(s4, 56, 492, 1168, 92, fill=C_PANEL2, line=C_LINE, line_w=1.2, rounded=True, radius=0.14)
    agendas = [
        ("1", "柱 1 のテーマ", ACCENTS["orange"]),
        ("2", "柱 2 のテーマ", ACCENTS["green"]),
        ("3", "柱 3 のテーマ", ACCENTS["blue"]),
        ("4", "柱 4 のテーマ", ACCENTS["purple"]),
    ]
    for i, (no, txt, col) in enumerate(agendas):
        ax = 82 + i * 286
        add_oval(s4, ax, 522, 34, 34, fill=col)
        add_textbox(s4, ax, 522, 34, 34, no, size_px=17, color=C_BG, bold=True, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
        add_textbox(s4, ax + 44, 522, 224, 34, txt, size_px=20, color=C_TEXT, bold=True, valign=MSO_ANCHOR.MIDDLE)
    add_notes(s4, "【1:05〜1:40】数字カードは最大3枚、アジェンダは3〜4柱に絞ることで、聞き手が全体像を即座に掴めます。")

    # ------------------------------------------------------------
    # 05. 図解・GIF＋要点ピル（Visual + Takeaway）
    # ------------------------------------------------------------
    s5 = prs.slides.add_slide(blank)
    add_stage_chrome(s5, "本題", ACCENTS["orange"], 5)
    add_header(s5, "本題 ／ 図解", "1枚の図解（またはGIF）で仕組みを10秒理解させる", ACCENTS["orange"])

    add_rect(s5, 190, 146, 900, 444, fill=C_PANEL, line=mix_rgb(C_BG, ACCENTS["orange"], 0.35), line_w=1.5, rounded=True, radius=0.04)
    add_textbox(
        s5, 220, 310, 840, 120,
        "図解画像 / アニメーション GIF 配置エリア（推奨 1280×640 = 2:1）\n※ Before/After の比較は左右2分割または2段階クリック推奨",
        size_px=21, color=C_MUTED, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE,
    )
    add_takeaway_pill(s5, "このスライドで一番伝えたい結論を1行でここに書く", ACCENTS["orange"], y=610)
    add_notes(s5, "【1:40〜2:15】図解＋要点ピルの標準レイアウト。Slidev 版では layout: gif に対応します。")

    # ------------------------------------------------------------
    # 06. 2カラム比較・実例（Case Study 2-Col）
    # ------------------------------------------------------------
    s6 = prs.slides.add_slide(blank)
    add_stage_chrome(s6, "本題", ACCENTS["green"], 6)
    add_header(s6, "本題 ／ 実例（2カラム）", "課題と解決策、または2つの実例を対比する", ACCENTS["green"])

    add_case_card(
        s6, 56, 166, 570, 420, "Before / 実例 01", "具体ツール・仕組み名 A",
        "何を解決するために導入したかを2行以内で書く。",
        ["具体的な運用ルールや仕組み 1", "チーム全員が守れた理由 2", "得られた数値・効果 3"],
        ACCENTS["orange"],
    )
    add_case_card(
        s6, 654, 166, 570, 420, "After / 実例 02", "具体ツール・仕組み名 B",
        "導入後の変化や再現可能なポイントを2行以内で書く。",
        ["具体的な運用ルールや仕組み 1", "手作業が減った定量結果 2", "他チームでも応用できる点 3"],
        ACCENTS["green"],
    )
    add_takeaway_pill(s6, "図解の直後に具体名と数値を出す「2ステップリズム」が最も伝わる", ACCENTS["green"], y=612, strong=True)
    add_notes(s6, "【2:15〜2:55】2カラム実例カード。Before/After の比較や、2つの主要ツールの紹介に使います。")

    # ------------------------------------------------------------
    # 07. 3つの約束カード（Rules 3-Col）
    # ------------------------------------------------------------
    s7 = prs.slides.add_slide(blank)
    add_stage_chrome(s7, "本題", ACCENTS["orange"], 7)
    add_header(s7, "本題 ／ 原則・ルール", "3つの約束カード（数字＋太字見出し＋簡潔な説明）", ACCENTS["orange"])

    rules = [
        ("01", "約束・原則タイトル 1", "抽象論ではなく「時間・頻度・数値」を入れて具体的に書く。", ACCENTS["orange"]),
        ("02", "約束・原則タイトル 2", "誰が読んでも同じ判断ができるルールに落とし込む。", ACCENTS["cyan"]),
        ("03", "約束・原則タイトル 3", "聞き手が明日から自分のチームに持ち帰れる表現にする。", ACCENTS["green"]),
    ]
    for i, (no, title, body, col) in enumerate(rules):
        rx = 56 + i * 398
        add_rect(s7, rx, 174, 372, 398, fill=mix_rgb(C_PANEL2, col, 0.10), line=mix_rgb(C_BG, col, 0.36), line_w=1.25, rounded=True, radius=0.06)
        add_textbox(s7, rx + 28, 204, 316, 70, no, size_px=54, color=col, bold=True)
        add_textbox(s7, rx + 28, 294, 316, 74, title, size_px=25, color=C_TEXT, bold=True, line_spacing=1.25)
        add_textbox(s7, rx + 28, 384, 316, 150, body, size_px=18, color=C_BODY, line_spacing=1.45)

    add_takeaway_pill(s7, "ルールは3つ以内に絞ると記憶に残る", ACCENTS["orange"], y=604)
    add_notes(s7, "【2:55〜3:35】3つの約束レイアウト。ハンドブックや設計原則を3本柱で伝えるときに使います。")

    # ------------------------------------------------------------
    # 08. 4グリッド実例（Case Study 2x2）
    # ------------------------------------------------------------
    s8 = prs.slides.add_slide(blank)
    add_stage_chrome(s8, "本題", ACCENTS["blue"], 8)
    add_header(s8, "本題 ／ 実例（2×2 グリッド）", "4つの観点・ツール・役割を一覧で整理する", ACCENTS["blue"])

    grid_items = [
        ("観点 01", "項目タイトル A", "1〜2行で役割と成果を端的にまとめる。", ["具体例・数値 1"], ACCENTS["cyan"]),
        ("観点 02", "項目タイトル B", "1〜2行で役割と成果を端的にまとめる。", ["具体例・数値 1"], ACCENTS["green"]),
        ("観点 03", "項目タイトル C", "1〜2行で役割と成果を端的にまとめる。", ["具体例・数値 1"], ACCENTS["orange"]),
        ("観点 04", "項目タイトル D", "1〜2行で役割と成果を端的にまとめる。", ["具体例・数値 1"], ACCENTS["purple"]),
    ]
    for i, (tag, title, lead, bullets, col) in enumerate(grid_items):
        gx = 56 + (i % 2) * 594
        gy = 154 + (i // 2) * 256
        add_case_card(s8, gx, gy, 574, 236, tag, title, lead, bullets, col, compact=True)
    add_notes(s8, "【3:35〜4:15】4枚グリッドレイアウト。職種別の取り組みや4つの自動化ツールを並べるのに適しています。")

    # ------------------------------------------------------------
    # 09. 実画面スクショ＋右2段解説（Screenshot Split）
    # ------------------------------------------------------------
    s9 = prs.slides.add_slide(blank)
    add_stage_chrome(s9, "仕組み", ACCENTS["green"], 9)
    add_header(s9, "仕組み ／ 実画面", "実画面スクリーンショット＋右2段解説（shot-split）", ACCENTS["green"])

    # 左：スクショカード
    add_rect(s9, 56, 154, 672, 496, fill=C_PANEL2, line=mix_rgb(C_BG, ACCENTS["green"], 0.42), line_w=1.4, rounded=True, radius=0.05)
    add_rect(s9, 70, 168, 644, 428, fill=rgb("#0a0b10"), line=rgb("#2a2d3a"), line_w=1.0, rounded=True, radius=0.04)
    add_textbox(
        s9, 90, 340, 604, 90,
        "ここにツール・UI・ゲームの\nスクリーンショットを配置（16:10〜16:9 推奨）",
        size_px=19, color=C_MUTED, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE,
    )
    add_textbox(s9, 76, 608, 360, 28, "画面タイトル（例：KillChord Conductor）", size_px=16, color=ACCENTS["green"], bold=True)
    add_textbox(s9, 440, 608, 270, 28, "補足キャプション", size_px=15, color=C_BODY, align=PP_ALIGN.RIGHT)

    # 右：解説カード2段
    add_case_card(
        s9, 752, 154, 472, 238, "ポイント 01", "画面で見せたい価値 1", "",
        ["どこに注目してほしいかを明示", "導入前と比べて何が改善したか"],
        ACCENTS["green"], compact=True,
    )
    add_case_card(
        s9, 752, 412, 472, 238, "ポイント 02", "画面で見せたい価値 2", "",
        ["定量的な成果・チームの反応", "今後の改善・横展開の予定"],
        ACCENTS["cyan"], compact=True,
    )
    add_notes(s9, "【4:15〜4:55】ダークテーマの UI スクショは #0e0f14 背景に自然に馴染みます。右側の解説は2段に絞ります。")

    # ------------------------------------------------------------
    # 10. タイムライン / マイルストーン（Timeline 3x2）
    # ------------------------------------------------------------
    s10 = prs.slides.add_slide(blank)
    add_stage_chrome(s10, "実践", ACCENTS["purple"], 10)
    add_header(s10, "実践 ／ タイムライン", "マイルストーン・進行の振り返り（6カード）", ACCENTS["purple"])

    milestones = [
        ("2025.10", "フェーズ 1：立ち上げ", "コア仕様確定・プロト検証", ACCENTS["cyan"]),
        ("2025.12", "フェーズ 2：プロト完成", "学内試遊・課題の洗い出し", ACCENTS["orange"]),
        ("2026.03", "フェーズ 3：アルファ版", "CI/CD・ツール基盤の自動化", ACCENTS["green"]),
        ("2026.06", "フェーズ 4：ベータ版", "審査会通過・量産フェーズ", ACCENTS["blue"]),
        ("2026.08", "フェーズ 5：展示準備", "展示ビルド固定・運営リハ", ACCENTS["purple"]),
        ("2026.09", "本番出展・達成", "目標達成と次期への振り返り", ACCENTS["red"]),
    ]
    for i, (when, title, desc, col) in enumerate(milestones):
        mx = 56 + (i % 3) * 396
        my = 176 + (i // 3) * 234
        add_rect(s10, mx, my, 376, 212, fill=mix_rgb(C_PANEL2, col, 0.10), line=mix_rgb(C_BG, col, 0.36), line_w=1.25, rounded=True, radius=0.06)
        add_textbox(s10, mx + 22, my + 20, 332, 26, when, size_px=15, color=col, bold=True)
        add_textbox(s10, mx + 22, my + 52, 332, 40, title, size_px=23, color=C_TEXT, bold=True)
        add_textbox(s10, mx + 22, my + 104, 332, 86, desc, size_px=17, color=C_BODY, line_spacing=1.4)
    add_notes(s10, "【4:55〜5:30】時系列の歩みやロードマップを示す6カード構成。時期・フェーズ名・成果の3要素に絞ります。")

    # ------------------------------------------------------------
    # 11. フォト3列 / ロゴ展示＋下部ハイライトバー
    # ------------------------------------------------------------
    s11 = prs.slides.add_slide(blank)
    add_stage_chrome(s11, "展望", ACCENTS["purple"], 11)
    add_header(s11, "展望 ／ 写真・出展紹介", "写真3列カード＋下部ハイライトバー（ロゴ枠にも対応）", ACCENTS["purple"])

    photos = [
        ("写真 / ロゴ 01", "トピックタイトル 1", "展示会の様子やストア公開画面など、視覚で伝わる実物写真を配置。", ACCENTS["cyan"], False),
        ("写真 / ロゴ 02", "トピックタイトル 2", "管理画面やタイトル上端を切らないよう上揃えトリミング推奨。", ACCENTS["green"], False),
        ("透過ロゴ用枠の例", "黒基調ロゴは明背景へ", "黒文字の公式ロゴは #f6f7fb の明るい枠に載せると視認性を保てる。", ACCENTS["purple"], True),
    ]
    for i, (tag, title, desc, col, is_logo) in enumerate(photos):
        fx = 56 + i * 396
        add_rect(s11, fx, 156, 374, 396, fill=mix_rgb(C_PANEL2, col, 0.09), line=mix_rgb(C_BG, col, 0.36), line_w=1.25, rounded=True, radius=0.05)
        thumb_bg = C_LOGO_BG if is_logo else rgb("#0a0b10")
        add_rect(s11, fx + 2, 158, 370, 200, fill=thumb_bg, line=rgb("#262834"), line_w=0.75)
        add_textbox(
            s11, fx + 18, 232, 338, 52,
            "公式ロゴ配置枠（明背景 #f6f7fb）" if is_logo else "写真・画面スクショ配置枠",
            size_px=15, color=rgb("#4a4e5e") if is_logo else C_MUTED, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE,
        )
        add_rect(s11, fx + 18, 374, 140, 26, fill=mix_rgb(C_BG, col, 0.18), line=mix_rgb(C_BG, col, 0.42), line_w=1.0, rounded=True, radius=0.45)
        add_textbox(s11, fx + 18, 374, 140, 26, tag, size_px=13, color=col, bold=True, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
        add_textbox(s11, fx + 18, 410, 338, 36, title, size_px=22, color=C_TEXT, bold=True)
        add_textbox(s11, fx + 18, 452, 338, 86, desc, size_px=15, color=C_BODY, line_spacing=1.4)

    # 下部ハイライトバー（ux-bar 相当）
    add_rect(s11, 56, 576, 1168, 78, fill=mix_rgb(C_PANEL2, ACCENTS["purple"], 0.14), line=mix_rgb(C_BG, ACCENTS["purple"], 0.45), line_w=1.2, rounded=True, radius=0.14)
    add_rect(s11, 80, 598, 140, 34, fill=ACCENTS["purple"], rounded=True, radius=0.45)
    add_textbox(s11, 80, 598, 140, 34, "NEXT ACTION", size_px=14, color=C_BG, bold=True, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    add_textbox(s11, 240, 588, 960, 28, "下部ハイライトバー：出展・改善方針など横断メッセージを1行で補足", size_px=19, color=C_TEXT, bold=True)
    add_textbox(s11, 240, 618, 960, 24, "具体的な次の一歩やスケジュール感を簡潔に追記する。", size_px=15, color=C_BODY)
    add_notes(s11, "【5:30〜6:05】写真3列カードと下部バー。透過黒ロゴを貼るときは右カードのように明るい背景枠を使います。")

    # ------------------------------------------------------------
    # 12. まとめ＆裏表紙（Summary & Closing + QR）
    # ------------------------------------------------------------
    s12 = prs.slides.add_slide(blank)
    add_stage_chrome(s12, "まとめ", ACCENTS["red"], 12)
    add_header(s12, "まとめ", "持ち帰ってほしい3つの鍵", ACCENTS["red"])

    keys = [
        ("1", "鍵 1 のタイトル", "聞き手が覚えるべき1行メッセージ", ACCENTS["orange"]),
        ("2", "鍵 2 のタイトル", "聞き手が覚えるべき1行メッセージ", ACCENTS["green"]),
        ("3", "鍵 3 のタイトル", "聞き手が覚えるべき1行メッセージ", ACCENTS["purple"]),
    ]
    for i, (no, title, desc, col) in enumerate(keys):
        kx = 56 + i * 398
        add_rect(s12, kx, 170, 372, 266, fill=mix_rgb(C_PANEL2, col, 0.11), line=mix_rgb(C_BG, col, 0.36), line_w=1.25, rounded=True, radius=0.06)
        add_oval(s12, kx + 28, 200, 56, 56, fill=col)
        add_textbox(s12, kx + 28, 200, 56, 56, no, size_px=26, color=C_BG, bold=True, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
        add_textbox(s12, kx + 28, 276, 316, 44, title, size_px=26, color=C_TEXT, bold=True)
        add_textbox(s12, kx + 28, 330, 316, 86, desc, size_px=18, color=C_BODY, line_spacing=1.4)

    # お礼テキスト
    add_textbox(s12, 56, 492, 920, 54, "ご清聴ありがとうございました", size_px=38, color=ACCENTS["red"], bold=True, align=PP_ALIGN.CENTER)
    add_textbox(s12, 56, 554, 920, 34, "Symphony Kill Chord ／ 発表者名・連絡先やSNS", size_px=19, color=C_MUTED, align=PP_ALIGN.CENTER)

    # 右下 QR コード配置枠
    add_rect(s12, 1030, 464, 186, 186, fill=C_WHITE, line=mix_rgb(C_BG, ACCENTS["red"], 0.5), line_w=1.5, rounded=True, radius=0.08)
    add_textbox(s12, 1042, 524, 162, 66, "QR コード\n配置枠\n(168×168)", size_px=15, color=rgb("#4a4e5e"), align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    add_notes(s12, "【6:05〜6:30】最後に3つの鍵を振り返って締めます。右下の白枠に公式リンクや試遊アンケートのQRコードを配置できます。")

    os.makedirs(os.path.dirname(OUT_PATH), exist_ok=True)
    prs.save(OUT_PATH)
    print(f"Generated PowerPoint template: {OUT_PATH} ({len(prs.slides)} slides)")


if __name__ == "__main__":
    build_template()
