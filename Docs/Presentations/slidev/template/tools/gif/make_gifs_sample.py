"""カスタム図解 GIF のサンプル生成器。

実行すると public/gif/, public/gif_once/, public/gif_still/, public/gif_last/ に
サンプル GIF（01_sample_flow.gif）と情報量計測用テキストログを出力する。

使い方:
    python tools/gif/make_gifs_sample.py
    python tools/gif/infoload.py gif public/gif docs/gif_infoload.json
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gifkit as gk


def make_sample_flow():
    """3ステップの流れを示すサンプル図解 GIF（1280x640, 約4秒）。"""
    clip = gk.Clip()
    steps = [
        ("01", "仕様・設計", "1枚の図解で仕組みを共有", gk.CYAN),
        ("02", "実装・自動化", "手作業を減らし品質を固定", gk.GREEN),
        ("03", "検証・発表", "数値と実画面で伝える", gk.RED),
    ]

    def draw(c: gk.Canvas, active_idx: int, prog: float = 1.0):
        c.text(640, 68, "概念図解 GIF のサンプル（2x スーパーサンプリング）", 30, gk.TEXT, anchor="mm")
        for i, (no, title, desc, col) in enumerate(steps):
            cx = 230 + i * 410
            cy = 340
            if i < active_idx:
                k = 1.0
            elif i == active_idx:
                k = gk.ease(prog)
            else:
                k = 0.0
            alpha_col = gk.mix(gk.DIMG, col, k)
            bg_col = gk.mix(gk.PANEL2, gk.mix(gk.PANEL, col, 0.16), k)
            c.rect(cx - 155, cy - 125, cx + 155, cy + 125, fill=bg_col, outline=alpha_col, width=3, r=20)
            c.circle(cx, cy - 55, 34, fill=alpha_col)
            c.text(cx, cy - 55, no, 26, gk.BG if k > 0.5 else gk.TEXT, anchor="mm")
            c.text(cx, cy + 18, title, 28, gk.mix(gk.SOFT, gk.TEXT, k), anchor="mm")
            c.text(cx, cy + 68, desc, 18, gk.mix(gk.GRAY, gk.SOFT, k), bold=False, anchor="mm")
            if i < 2:
                ax0, ax1 = cx + 168, cx + 242
                arrow_col = col if i < active_idx else gk.GRID
                c.arrow(ax0, cy, ax1, cy, fill=arrow_col, width=5, head=14)

    clip.hold(lambda c, p, t: draw(c, -1, 0.0), 0.4)
    for idx in range(3):
        clip.add(lambda c, p, t, i=idx: draw(c, i, p), 0.8)
    clip.hold(lambda c, p, t: draw(c, 2, 1.0), 1.2)
    gk.save_gif_bundle(clip.frames, "01_sample_flow")


if __name__ == "__main__":
    make_sample_flow()
