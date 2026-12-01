"""Docs/Movies 用の共通スライド描画・レイアウト検証モジュール。

1920x1080 のキャンバスに対して、下部字幕エリア（Y >= 850）に被らないセーフエリア
（Y <= 840）と横枠のはみ出しを自動検証しながら、統一デザインのスライド画像を生成する。
"""
from dataclasses import dataclass
import os
import re
from PIL import Image, ImageDraw, ImageFont

from movie_common import find_font

W, H = 1920, 1080
SAFE_Y = 840
MARGIN_X = 80

COLORS = {
    "BG": (250, 248, 244),
    "INK": (40, 40, 48),
    "MUTE": (130, 130, 142),
    "CARD": (255, 255, 255),
    "BORDER": (218, 222, 230),
    "CODEBG": (40, 42, 54),
    "HLBG": (70, 60, 40),
    "MB": (70, 120, 200),
    "PU": (220, 110, 60),
    "OK": (46, 145, 85),
    "NG": (200, 60, 60),
    "PURPLE": (130, 90, 195),
    "TEAL": (35, 130, 175),
    "GREEN": (55, 145, 120),
    "KW": (198, 120, 221),
    "TY": (97, 175, 239),
    "CM": (120, 150, 120),
    "TX": (230, 230, 230),
    "ST": (152, 195, 121),
}

ACCENTS = {
    "blue": COLORS["MB"],
    "orange": COLORS["PU"],
    "green": COLORS["GREEN"],
    "purple": COLORS["PURPLE"],
    "teal": COLORS["TEAL"],
}

CS_KEYWORDS = {
    "using", "namespace", "public", "private", "protected", "internal", "sealed",
    "static", "readonly", "class", "struct", "interface", "void", "bool", "int",
    "float", "string", "var", "in", "out", "ref", "new", "return", "if", "else",
    "throw", "get", "set", "async", "await", "true", "false", "null",
}


@dataclass(frozen=True)
class LayoutIssue:
    """スライド描画時に検知されたレイアウト逸脱。"""

    slide: str
    message: str


class SlideCanvas:
    """境界チェック付きで 1 枚のスライドを描画するラッパー。"""

    def __init__(self, im, draw, accent, font_path, slide_name, issues):
        self.im = im
        self.draw = draw
        self.accent = accent
        self.font_path = font_path
        self.slide_name = slide_name
        self.issues = issues
        self._fonts = {}

    def font(self, size):
        if size not in self._fonts:
            self._fonts[size] = ImageFont.truetype(self.font_path, int(size))
        return self._fonts[size]

    def _record(self, message):
        self.issues.append(LayoutIssue(self.slide_name, message))

    def _check_box_bounds(self, x0, y0, x1, y1, label="box", safe_y=SAFE_Y):
        if x0 < 20 or x1 > W - 20:
            self._record(f"{label}: horizontal out of bounds ({x0:.0f}..{x1:.0f})")
        if y0 < 0 or y1 > safe_y:
            self._record(f"{label}: vertical out of safe area ({y0:.0f}..{y1:.0f} > {safe_y})")

    def box(self, xy, radius=16, fill=COLORS["CARD"], outline=None, width=2, safe_y=SAFE_Y):
        x0, y0, x1, y1 = xy
        self._check_box_bounds(x0, y0, x1, y1, "box", safe_y=safe_y)
        self.draw.rounded_rectangle(xy, radius=radius, fill=fill, outline=outline, width=width)

    def text(self, xy, text, size=32, fill=COLORS["INK"], max_w=None, safe_y=SAFE_Y):
        x, y = xy
        fnt = self.font(size)
        lines = str(text).split("\n")
        line_h = int(size * 1.3)
        limit_w = max_w if max_w is not None else (W - 40 - x)
        for i, line in enumerate(lines):
            w = self.draw.textlength(line, font=fnt)
            if w > limit_w + 1:
                self._record(f"text overflow ({w:.0f} > {limit_w:.0f}): {line[:30]!r}")
            yy = y + i * line_h
            if yy + size > safe_y:
                self._record(f"text below safe area (y={yy + size:.0f} > {safe_y}): {line[:30]!r}")
        self.draw.text((x, y), str(text), font=fnt, fill=fill)
        return len(lines) * line_h

    def ctext(self, cx, y, text, size=32, fill=COLORS["INK"], safe_y=SAFE_Y):
        fnt = self.font(size)
        lines = str(text).split("\n")
        line_h = int(size * 1.3)
        for i, line in enumerate(lines):
            w = self.draw.textlength(line, font=fnt)
            x0 = cx - w / 2
            x1 = cx + w / 2
            yy = y + i * line_h
            if x0 < 40 or x1 > W - 40:
                self._record(f"ctext horizontal overflow ({x0:.0f}..{x1:.0f}): {line[:30]!r}")
            if yy + size > safe_y:
                self._record(f"ctext below safe area (y={yy + size:.0f} > {safe_y}): {line[:30]!r}")
            self.draw.text((x0, yy), line, font=fnt, fill=fill)
        return len(lines) * line_h

    def wrap_lines(self, text, size, max_w):
        fnt = self.font(size)
        rows = []
        for para in str(text).split("\n"):
            if not para:
                rows.append("")
                continue
            cur = ""
            for ch in para:
                if cur and self.draw.textlength(cur + ch, font=fnt) > max_w:
                    rows.append(cur)
                    cur = ch
                else:
                    cur += ch
            rows.append(cur)
        return rows

    def wrapped_text(self, x, y, text, size=30, fill=COLORS["INK"], max_w=1720, line_spacing=1.35, safe_y=SAFE_Y):
        fnt = self.font(size)
        rows = self.wrap_lines(text, size, max_w)
        lh = int(size * line_spacing)
        for i, row in enumerate(rows):
            yy = y + i * lh
            if yy + size > safe_y:
                self._record(f"wrapped_text below safe area (y={yy + size:.0f} > {safe_y}): {row[:30]!r}")
            self.draw.text((x, yy), row, font=fnt, fill=fill)
        return len(rows) * lh

    def code(self, x, y, w, lines, size=30, hl=None, auto_fit=True, safe_y=SAFE_Y):
        pad_x = 28
        usable_w = w - pad_x * 2
        cur_size = size
        if auto_fit:
            while cur_size > 20:
                fnt = self.font(cur_size)
                max_line_w = max((self.draw.textlength(line, font=fnt) for line in lines), default=0)
                if max_line_w <= usable_w:
                    break
                cur_size -= 1

        fnt = self.font(cur_size)
        max_line_w = max((self.draw.textlength(line, font=fnt) for line in lines), default=0)
        if max_line_w > usable_w + 1:
            self._record(f"code line overflow ({max_line_w:.0f} > {usable_w:.0f}) at size={cur_size}")

        lh = int(cur_size * 1.45)
        h = lh * len(lines) + 44
        self._check_box_bounds(x, y, x + w, y + h, "code", safe_y=safe_y)
        self.draw.rounded_rectangle((x, y, x + w, y + h), radius=16, fill=COLORS["CODEBG"])

        for i, line in enumerate(lines):
            yy = y + 22 + i * lh
            if hl and i in hl:
                self.draw.rectangle((x + 6, yy - 4, x + w - 6, yy + lh - 8), fill=COLORS["HLBG"])
            cx = x + pad_x
            main_part, sep, comment_part = line.partition("//")
            if line.lstrip().startswith("//"):
                self.draw.text((cx, yy), line, font=fnt, fill=COLORS["CM"])
                continue
            for tok in re.split(r"(\W)", main_part):
                if not tok:
                    continue
                if tok in CS_KEYWORDS:
                    col = COLORS["KW"]
                elif tok[:1].isupper():
                    col = COLORS["TY"]
                elif tok.startswith('"'):
                    col = COLORS["ST"]
                else:
                    col = COLORS["TX"]
                self.draw.text((cx, yy), tok, font=fnt, fill=col)
                cx += self.draw.textlength(tok, font=fnt)
            if sep:
                self.draw.text((cx, yy), "//" + comment_part, font=fnt, fill=COLORS["CM"])
        return h


class SlideDeck:
    """共通レイアウトで研修スライド群を生成・検証するビルダー。"""

    def __init__(self, out_dir, chapter_label, accent=COLORS["MB"], strict=True):
        self.out_dir = out_dir
        os.makedirs(self.out_dir, exist_ok=True)
        self.chapter_label = chapter_label
        self.accent = accent
        self.strict = strict
        self.font_path = find_font()
        self.issues = []
        self.saved_files = []

    def new_slide(self, heading=None, filename="slide.png"):
        im = Image.new("RGB", (W, H), COLORS["BG"])
        d = ImageDraw.Draw(im)
        canvas = SlideCanvas(im, d, self.accent, self.font_path, filename, self.issues)
        if heading:
            d.rectangle((0, 0, W, 120), fill=COLORS["CARD"])
            d.rectangle((0, 116, W, 122), fill=self.accent)
            label_font = canvas.font(28)
            label_w = d.textlength(self.chapter_label, font=label_font)
            label_x = W - MARGIN_X - label_w
            d.text((label_x, 46), self.chapter_label, font=label_font, fill=COLORS["MUTE"])
            head_size = 52
            while head_size > 34 and d.textlength(heading, font=canvas.font(head_size)) > label_x - 110:
                head_size -= 2
            d.text((MARGIN_X, 30), heading, font=canvas.font(head_size), fill=COLORS["INK"])
        return canvas

    def save(self, canvas, filename):
        path = os.path.join(self.out_dir, filename)
        canvas.im.save(path)
        self.saved_files.append(path)
        return path

    def title_slide(self, filename, title, subtitle, series="新規メンバー研修"):
        c = self.new_slide(filename=filename)
        c.draw.rectangle((0, 380, W, 390), fill=self.accent)
        c.ctext(W / 2, 230, series, size=60, fill=COLORS["MUTE"])
        title_size = 100
        while title_size > 56 and c.draw.textlength(title, font=c.font(title_size)) > W - 160:
            title_size -= 4
        c.ctext(W / 2, 420, title, size=title_size, fill=COLORS["INK"])
        sub_size = 44
        while sub_size > 28 and c.draw.textlength(subtitle, font=c.font(sub_size)) > W - 160:
            sub_size -= 2
        c.ctext(W / 2, 580, subtitle, size=sub_size, fill=self.accent)
        return self.save(c, filename)

    def credit_slide(self, filename="credit.png", team="Symphony Kill Chord 開発チーム",
                     voices="VOICEVOX:四国めたん / VOICEVOX:ずんだもん"):
        c = self.new_slide(filename=filename)
        c.ctext(W / 2, 300, "ご視聴ありがとうございました", size=72, fill=COLORS["INK"])
        c.ctext(W / 2, 470, voices, size=44, fill=COLORS["MUTE"])
        c.ctext(W / 2, 560, f"制作: {team}", size=36, fill=COLORS["MUTE"])
        return self.save(c, filename)

    def bullets_slide(self, filename, heading, items, lead=None, footer=None):
        c = self.new_slide(heading, filename=filename)
        y_top = 155
        if lead:
            c.box((MARGIN_X, y_top, W - MARGIN_X, y_top + 96), radius=16,
                  fill=(235, 242, 252), outline=self.accent, width=3)
            c.text((MARGIN_X + 35, y_top + 28), lead, size=34, fill=COLORS["INK"], max_w=W - MARGIN_X * 2 - 70)
            y_top += 120

        y_bottom = SAFE_Y - (90 if footer else 20)
        n = max(len(items), 1)
        slot = (y_bottom - y_top) / n
        card_h = min(145, max(78, int(slot - 16)))
        head_size = 36 if card_h >= 110 else 30
        body_size = 28 if card_h >= 110 else 24

        for i, item in enumerate(items):
            y = int(y_top + i * slot)
            c.box((MARGIN_X, y, W - MARGIN_X, y + card_h), radius=16,
                  fill=COLORS["CARD"], outline=COLORS["BORDER"], width=2)
            r = min(28, max(20, card_h // 4))
            cx = MARGIN_X + 54
            cy = y + card_h // 2
            c.draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=self.accent)
            c.ctext(cx, cy - r // 2 - 4, str(i + 1), size=int(r * 1.15), fill=COLORS["CARD"])

            text_x = MARGIN_X + 115
            max_w = W - MARGIN_X - 35 - text_x
            if isinstance(item, tuple):
                head, desc = item
                c.text((text_x, y + 14), head, size=head_size, fill=COLORS["INK"], max_w=max_w)
                c.wrapped_text(text_x, y + 14 + int(head_size * 1.28), desc, size=body_size,
                               fill=COLORS["MUTE"], max_w=max_w, safe_y=y + card_h + 2)
            else:
                c.wrapped_text(text_x, y + max(16, (card_h - head_size) // 2 - 4), str(item),
                               size=head_size, fill=COLORS["INK"], max_w=max_w, safe_y=y + card_h + 2)

        if footer:
            c.ctext(W / 2, SAFE_Y - 56, footer, size=34, fill=self.accent)
        return self.save(c, filename)

    def table_slide(self, filename, heading, headers, rows, col_ratios=None, note=None):
        c = self.new_slide(heading, filename=filename)
        total_w = W - MARGIN_X * 2
        if not col_ratios:
            col_ratios = [1.0 / len(headers)] * len(headers)
        col_xs = [MARGIN_X + 30]
        for ratio in col_ratios[:-1]:
            col_xs.append(col_xs[-1] + int((total_w - 60) * ratio))

        y = 150
        c.box((MARGIN_X, y, W - MARGIN_X, y + 58), radius=10, fill=self.accent, outline=None, width=0)
        for x, h_text in zip(col_xs, headers):
            c.text((x, y + 14), h_text, size=28, fill=COLORS["CARD"])

        note_reserve = 140 if note else 20
        avail = SAFE_Y - note_reserve - (y + 68)
        n = max(len(rows), 1)
        step = avail / n
        row_h = min(96, max(54, int(step - 10)))
        font_sz = 28 if row_h >= 66 else 24

        for i, row in enumerate(rows):
            ry = int(y + 68 + i * step)
            c.box((MARGIN_X, ry, W - MARGIN_X, ry + row_h), radius=10,
                  fill=COLORS["CARD"], outline=COLORS["BORDER"], width=2)
            for j, cell in enumerate(row):
                col = self.accent if j == 0 else COLORS["INK"]
                next_x = col_xs[j + 1] - 18 if j + 1 < len(col_xs) else (W - MARGIN_X - 24)
                c.text((col_xs[j], ry + max(12, (row_h - font_sz) // 2 - 2)), cell,
                       size=font_sz, fill=col, max_w=next_x - col_xs[j])

        if note:
            ny = SAFE_Y - 125
            c.box((MARGIN_X, ny, W - MARGIN_X, SAFE_Y - 10), radius=14,
                  fill=(253, 240, 232), outline=COLORS["PU"], width=3)
            if isinstance(note, tuple):
                c.text((MARGIN_X + 32, ny + 14), note[0], size=30, fill=COLORS["PU"], max_w=total_w - 64)
                c.text((MARGIN_X + 32, ny + 58), note[1], size=27, fill=COLORS["INK"], max_w=total_w - 64)
            else:
                c.text((MARGIN_X + 32, ny + 36), note, size=29, fill=COLORS["INK"], max_w=total_w - 64)
        return self.save(c, filename)

    def code_slide(self, filename, heading, lines, notes=None, source_path=None, hl=None, footer=None):
        c = self.new_slide(heading, filename=filename)
        y = 148
        if source_path:
            c.text((MARGIN_X, y), source_path, size=26, fill=COLORS["MUTE"])
            y += 42

        code_w = 1120 if notes else (W - MARGIN_X * 2)
        c.code(MARGIN_X, y, code_w, lines, size=29, hl=hl, auto_fit=True)

        if notes:
            nx = MARGIN_X + code_w + 36
            nw = W - MARGIN_X - nx
            avail_h = (SAFE_Y - (75 if footer else 20)) - y
            step = avail_h / max(len(notes), 1)
            card_h = min(175, max(105, int(step - 16)))
            for i, note in enumerate(notes):
                ny = int(y + i * step)
                col = note[2] if len(note) >= 3 else self.accent
                c.box((nx, ny, nx + nw, ny + card_h), radius=14, fill=COLORS["CARD"], outline=col, width=3)
                c.text((nx + 24, ny + 16), note[0], size=30, fill=col, max_w=nw - 48)
                c.wrapped_text(nx + 24, ny + 62, note[1], size=26, fill=COLORS["INK"],
                               max_w=nw - 48, safe_y=ny + card_h + 2)

        if footer:
            c.ctext(W / 2, SAFE_Y - 54, footer, size=32, fill=self.accent)
        return self.save(c, filename)

    def compare_slide(self, filename, heading, left, right, footer=None):
        c = self.new_slide(heading, filename=filename)
        col_w = 850
        y = 165
        h = (SAFE_Y - (85 if footer else 25)) - y
        for idx, panel in enumerate((left, right)):
            x = MARGIN_X + idx * (col_w + 60)
            col = panel.get("color", self.accent)
            bg = panel.get("bg", COLORS["CARD"])
            c.box((x, y, x + col_w, y + h), radius=18, fill=bg, outline=col, width=4)
            c.ctext(x + col_w / 2, y + 28, panel["title"], size=42, fill=col)
            cy = y + 110
            line_size = 30
            avail_lines = panel.get("lines", [])
            if len(avail_lines) > 6:
                line_size = 26
            for line in avail_lines:
                used = c.wrapped_text(x + 42, cy, "・" + line, size=line_size,
                                      fill=COLORS["INK"], max_w=col_w - 84, safe_y=y + h)
                cy += used + 16

        if footer:
            c.ctext(W / 2, SAFE_Y - 56, footer, size=34, fill=self.accent)
        return self.save(c, filename)

    def verify_all(self):
        if self.issues:
            lines = [f"  - [{it.slide}] {it.message}" for it in self.issues]
            summary = "スライドレイアウト検証で問題を検出:\n" + "\n".join(lines)
            if self.strict:
                raise RuntimeError(summary)
            print(summary)
        else:
            print(f"OK: {len(self.saved_files)} slides in {self.out_dir} (layout verified)")
