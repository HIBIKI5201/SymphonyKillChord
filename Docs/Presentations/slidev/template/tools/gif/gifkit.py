"""Symphony Kill Chord 発表資料用 GIF の共通部品。1280x640 で描き、2 倍で描いて縮小する。"""
import json
import math
import os
from PIL import Image, ImageDraw, ImageFont

ROOT_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FONT_DIR = os.path.join(ROOT_DIR, "public", "fonts")
W, H = 1280, 640
SS = 2  # supersample
FPS = 20

BG = (14, 15, 20)
PANEL = (26, 28, 36)
PANEL2 = (21, 22, 29)
GRID = (60, 64, 78)
DIMG = (82, 86, 104)
SOFT = (150, 154, 168)
GRAY = (118, 122, 138)
TEXT = (242, 242, 242)
WHITE = (255, 255, 255)

RED = (230, 40, 60)
ORANGE = (255, 138, 31)
YELLOW = (255, 210, 31)
GREEN = (61, 220, 132)
CYAN = (62, 200, 240)
BLUE = (59, 108, 255)
PURPLE = (166, 92, 255)

_fonts = {}


def font(size, bold=True):
    key = (size, bold)
    if key not in _fonts:
        name = "BIZUDPGothic-Bold.ttf" if bold else "BIZUDPGothic-Regular.ttf"
        candidates = [
            os.path.join(FONT_DIR, name),
            r"C:\Windows\Fonts\BIZ-UDGothicB.ttc" if bold else r"C:\Windows\Fonts\BIZ-UDGothicR.ttc",
            r"C:\Windows\Fonts\meiryob.ttc" if bold else r"C:\Windows\Fonts\meiryo.ttc",
            r"C:\Windows\Fonts\YuGothB.ttc" if bold else r"C:\Windows\Fonts\YuGothR.ttc",
        ]
        chosen = next((p for p in candidates if os.path.exists(p)), None)
        if chosen is None:
            raise FileNotFoundError(
                f"フォントが見つかりません。public/fonts/{name} を配置してください。"
            )
        _fonts[key] = ImageFont.truetype(chosen, size * SS)
    return _fonts[key]


class Canvas:
    def __init__(self, bg=BG):
        self.im = Image.new("RGB", (W * SS, H * SS), bg)
        self.d = ImageDraw.Draw(self.im)
        self.texts = []  # 情報量の計測用に、描いた文字と位置を記録する

    def s(self, v):
        return int(round(v * SS))

    def rect(self, x0, y0, x1, y1, fill=None, outline=None, width=1, r=0):
        box = [self.s(x0), self.s(y0), self.s(x1), self.s(y1)]
        if box[2] < box[0]:
            box[0], box[2] = box[2], box[0]
        if box[3] < box[1]:
            box[1], box[3] = box[3], box[1]
        if r:
            self.d.rounded_rectangle(
                box, radius=self.s(r), fill=fill, outline=outline, width=self.s(width) if outline else 0
            )
        else:
            self.d.rectangle(box, fill=fill, outline=outline, width=self.s(width) if outline else 0)

    def line(self, x0, y0, x1, y1, fill=TEXT, width=2):
        self.d.line([self.s(x0), self.s(y0), self.s(x1), self.s(y1)], fill=fill, width=self.s(width))

    def dashed_rect(self, x0, y0, x1, y1, outline=SOFT, width=2, dash=14, gap=10):
        for (ax, ay, bx, by) in [(x0, y0, x1, y0), (x1, y0, x1, y1), (x1, y1, x0, y1), (x0, y1, x0, y0)]:
            dist = math.hypot(bx - ax, by - ay)
            if dist <= 0:
                continue
            dx, dy = (bx - ax) / dist, (by - ay) / dist
            pos = 0.0
            while pos < dist:
                end = min(dist, pos + dash)
                self.line(ax + dx * pos, ay + dy * pos, ax + dx * end, ay + dy * end, outline, width)
                pos += dash + gap

    def circle(self, x, y, r, fill=None, outline=None, width=2):
        self.d.ellipse(
            [self.s(x - r), self.s(y - r), self.s(x + r), self.s(y + r)],
            fill=fill,
            outline=outline,
            width=self.s(width) if outline else 0,
        )

    def poly(self, pts, fill):
        self.d.polygon([(self.s(x), self.s(y)) for x, y in pts], fill=fill)

    def text(self, x, y, s, size=28, fill=TEXT, bold=True, anchor="la"):
        self.d.text((self.s(x), self.s(y)), s, font=font(size, bold), fill=fill, anchor=anchor)
        if s.strip():
            b = self.d.textbbox((self.s(x), self.s(y)), s, font=font(size, bold), anchor=anchor)
            self.texts.append({"s": s, "size": size, "box": [v / SS for v in b]})

    def text_w(self, s, size=28, bold=True):
        return self.d.textlength(s, font=font(size, bold)) / SS

    def arrow(self, x0, y0, x1, y1, fill=TEXT, width=3, head=12):
        ang = math.atan2(y1 - y0, x1 - x0)
        ex = x1 - head * 0.75 * math.cos(ang)
        ey = y1 - head * 0.75 * math.sin(ang)
        self.line(x0, y0, ex, ey, fill, width)
        p1 = (x1 - head * math.cos(ang - 0.45), y1 - head * math.sin(ang - 0.45))
        p2 = (x1 - head * math.cos(ang + 0.45), y1 - head * math.sin(ang + 0.45))
        self.poly([(x1, y1), p1, p2], fill)

    def check(self, cx, cy, r, fill=GREEN, fg=BG):
        self.circle(cx, cy, r, fill=fill)
        self.line(cx - r * 0.45, cy + r * 0.02, cx - r * 0.1, cy + r * 0.38, fg, max(2, int(r * 0.22)))
        self.line(cx - r * 0.12, cy + r * 0.38, cx + r * 0.5, cy - r * 0.34, fg, max(2, int(r * 0.22)))

    def frame(self):
        f = self.im.resize((W, H), Image.LANCZOS)
        f.info["texts"] = list(self.texts)
        return f


class Clip:
    def __init__(self, fps=FPS):
        self.fps = fps
        self.frames = []
        self.t = 0.0

    def add(self, fn, sec):
        n = max(1, int(round(sec * self.fps)))
        for i in range(n):
            p = i / max(1, n - 1) if n > 1 else 1.0
            c = Canvas()
            fn(c, p, self.t + i / self.fps)
            self.frames.append(c.frame())
        self.t += sec

    def hold(self, fn, sec):
        n = max(1, int(round(sec * self.fps)))
        c = Canvas()
        fn(c, 1.0, self.t)
        fr = c.frame()
        for _ in range(n):
            f_copy = fr.copy()
            f_copy.info["texts"] = list(fr.info["texts"])
            self.frames.append(f_copy)
        self.t += sec


def mix(c1, c2, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(round(a + (b - a) * t)) for a, b in zip(c1, c2))


def dim(c, k=0.35):
    return mix(BG, c, k)


def ease(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def save_gif_bundle(frames, name, fps=FPS, colors=160):
    """gif/（ループ）、gif_once/（1回再生して最後で停止）、gif_still/（最初のコマPNG）、gif_last/（最終コマPNG）を一括出力する。"""
    gif_dir = os.path.join(ROOT_DIR, "public", "gif")
    once_dir = os.path.join(ROOT_DIR, "public", "gif_once")
    still_dir = os.path.join(ROOT_DIR, "public", "gif_still")
    last_dir = os.path.join(ROOT_DIR, "public", "gif_last")
    os.makedirs(gif_dir, exist_ok=True)
    os.makedirs(once_dir, exist_ok=True)
    os.makedirs(still_dir, exist_ok=True)
    os.makedirs(last_dir, exist_ok=True)

    gif_path = os.path.join(gif_dir, f"{name}.gif")
    once_path = os.path.join(once_dir, f"{name}.gif")
    still_path = os.path.join(still_dir, f"{name}.png")
    last_path = os.path.join(last_dir, f"{name}.png")

    # 計測用の文字ログ
    log = {"fps": fps, "frames": [f.info.get("texts", []) for f in frames]}
    with open(os.path.join(gif_dir, f"{name}.texts.json"), "w", encoding="utf-8") as fp:
        json.dump(log, fp, ensure_ascii=False)

    # 静止画（最初のコマ＆最終コマ）
    frames[0].save(still_path)
    frames[-1].save(last_path)

    # 全フレーム共通パレット
    step = max(1, len(frames) // 16)
    sample = frames[::step] + [frames[-1]]
    sw, sh = sample[0].size
    atlas = Image.new("RGB", (sw, sh * len(sample)))
    for i, f in enumerate(sample):
        atlas.paste(f, (0, sh * i))
    pal = atlas.quantize(colors=colors, method=Image.Quantize.MEDIANCUT)
    p = pal.getpalette()[: colors * 3]
    best = min(range(colors), key=lambda i: sum((p[i * 3 + j] - BG[j]) ** 2 for j in range(3)))
    p[best * 3 : best * 3 + 3] = list(BG)
    pal.putpalette(p)
    q = [f.quantize(palette=pal, dither=Image.Dither.NONE) for f in frames]

    dur = int(round(1000 / fps))
    # ループ版（先頭の待機フレームも含めてループ）
    q[0].save(gif_path, save_all=True, append_images=q[1:], duration=dur, loop=0, optimize=True, disposal=1)

    # 1回だけ再生版（クリック前は gif_still を既に見せているため、先頭の同一静止フレームを1コマ=0.05sに詰めて即動き出すようにする）
    b0 = frames[0].tobytes()
    first_diff = next((idx for idx in range(1, len(frames)) if frames[idx].tobytes() != b0), 1)
    q_once = [q[0]] + q[first_diff:]
    q_once[0].save(once_path, save_all=True, append_images=q_once[1:], duration=dur, optimize=True, disposal=1)
    print(f"saved {name}: loop={len(frames)}f ({len(frames)/fps:.1f}s) / once={len(q_once)}f ({len(q_once)/fps:.1f}s, trimmed {first_diff-1}f)")
