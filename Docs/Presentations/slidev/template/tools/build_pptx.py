"""Slidev の書き出し PNG（docs/audit_slides/）と動く GIF・動画・扉波形/拍点ループGIF・台本を組み合わせて
審査会資料フォーマット完全再現の PowerPoint 版を生成する。
"""
import argparse
import json
import math
import os
import re
from PIL import Image, ImageDraw
from lxml import etree
from pptx import Presentation
from pptx.util import Emu

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
EMU = 914400 / 96  # 1280x720 px -> EMU
PNS = "http://schemas.openxmlformats.org/presentationml/2006/main"
FPS = 20
FRAMES = 20  # BPM 60 = 1秒ループ


def make_still_with_play_badge(still_path, out_path):
    """Slidev版と同じ右下の控えめな ▶ 再生アイコンを重ねた待機静止画を生成する。"""
    base = Image.open(still_path).convert("RGBA")
    w, h = base.size
    ov = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    # 1280x640（カード表示900x450の約1.42倍）に比例した丸ボタン
    r = 24
    cx = w - 24 - r
    cy = h - 22 - r
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(255, 255, 255, 22), outline=(255, 255, 255, 50), width=2)
    tri = [(cx - 6, cy - 10), (cx - 6, cy + 10), (cx + 11, cy)]
    d.polygon(tri, fill=(255, 255, 255, 185))
    Image.alpha_composite(base, ov).convert("RGB").save(out_path)


def resolve_loop_gif(first_gif: str, loop_map: dict) -> str:
    """ループ版 PPTX 用に合体ループ GIF があれば優先解決する。"""
    if first_gif in loop_map:
        return loop_map[first_gif]
    # 命名規約: XXa_*.gif -> public/gif/XX_*.gif（a/bが付かない合体版）があれば優先
    m = re.match(r"^(\d+)a_(.+)\.gif$", first_gif)
    if m:
        prefix = m.group(1) + "_"
        gif_dir = os.path.join("public", "gif")
        if os.path.isdir(gif_dir):
            for fn in sorted(os.listdir(gif_dir)):
                if fn.startswith(prefix) and fn.endswith(".gif"):
                    return fn
    return first_gif


def add_click_appear_timing(slide, spids):
    """指定 spids（1個または2個）に PowerPoint 正規の「クリック時に開始（アピール）」を順番に付与する。"""
    if isinstance(spids, (int, str)):
        spids = [spids]
    click_blocks = []
    bld_blocks = []
    nid = 3
    for idx, spid in enumerate(spids):
        c1, c2, c3, c4 = nid, nid + 1, nid + 2, nid + 3
        nid += 4
        click_blocks.append(f"""
                    <p:par>
                      <p:cTn id="{c1}" fill="hold">
                        <p:stCondLst>
                          <p:cond delay="indefinite"/>
                        </p:stCondLst>
                        <p:childTnLst>
                          <p:par>
                            <p:cTn id="{c2}" fill="hold">
                              <p:stCondLst>
                                <p:cond delay="0"/>
                              </p:stCondLst>
                              <p:childTnLst>
                                <p:par>
                                  <p:cTn id="{c3}" presetID="1" presetClass="entr" presetSubtype="0" fill="hold" grpId="{idx}" nodeType="clickEffect">
                                    <p:stCondLst>
                                      <p:cond delay="0"/>
                                    </p:stCondLst>
                                    <p:childTnLst>
                                      <p:set>
                                        <p:cBhvr>
                                          <p:cTn id="{c4}" dur="1" fill="hold">
                                            <p:stCondLst>
                                              <p:cond delay="0"/>
                                            </p:stCondLst>
                                          </p:cTn>
                                          <p:tgtEl>
                                            <p:spTgt spid="{spid}"/>
                                          </p:tgtEl>
                                          <p:attrNameLst>
                                            <p:attrName>style.visibility</p:attrName>
                                          </p:attrNameLst>
                                        </p:cBhvr>
                                        <p:to>
                                          <p:strVal val="visible"/>
                                        </p:to>
                                      </p:set>
                                    </p:childTnLst>
                                  </p:cTn>
                                </p:par>
                              </p:childTnLst>
                            </p:cTn>
                          </p:par>
                        </p:childTnLst>
                      </p:cTn>
                    </p:par>""")
        bld_blocks.append(f'<p:bldP spid="{spid}" grpId="{idx}"/>')

    xml = f"""
    <p:timing xmlns:p="{PNS}">
      <p:tnLst>
        <p:par>
          <p:cTn id="1" dur="indefinite" restart="never" nodeType="tmRoot">
            <p:childTnLst>
              <p:seq concurrent="1" nextAc="seek">
                <p:cTn id="2" dur="indefinite" nodeType="mainSeq">
                  <p:childTnLst>
                    {"".join(click_blocks)}
                  </p:childTnLst>
                </p:cTn>
                <p:prevCondLst>
                  <p:cond evt="onPrev" delay="0">
                    <p:tgtEl><p:sldTgt/></p:tgtEl>
                  </p:cond>
                </p:prevCondLst>
                <p:nextCondLst>
                  <p:cond evt="onNext" delay="0">
                    <p:tgtEl><p:sldTgt/></p:tgtEl>
                  </p:cond>
                </p:nextCondLst>
              </p:seq>
            </p:childTnLst>
          </p:cTn>
        </p:par>
      </p:tnLst>
      <p:bldLst>
        {"".join(bld_blocks)}
      </p:bldLst>
    </p:timing>
    """
    tm_el = etree.fromstring(xml.encode("utf-8"))
    root = slide._element
    old = root.find(f"{{{PNS}}}timing")
    if old is not None:
        root.remove(old)
    ext = root.find(f"{{{PNS}}}extLst")
    if ext is not None:
        ext.addprevious(tm_el)
    else:
        root.append(tm_el)


def hex_to_rgb(h):
    h = h.strip().lstrip("#")
    if len(h) == 3:
        h = "".join(c * 2 for c in h)
    return tuple(int(h[i : i + 2], 16) for i in (0, 2, 4))


def save_seamless_gif(rgb_frames, path, colors=96):
    atlas = Image.new("RGB", (rgb_frames[0].width, rgb_frames[0].height * len(rgb_frames)))
    for idx, fr in enumerate(rgb_frames):
        atlas.paste(fr, (0, fr.height * idx))
    pal = atlas.quantize(colors=colors, method=Image.Quantize.MEDIANCUT)
    q = [fr.quantize(palette=pal, dither=Image.Dither.NONE) for fr in rgb_frames]
    q[0].save(path, save_all=True, append_images=q[1:], duration=int(1000 / FPS), loop=0, optimize=True, disposal=1)


def make_slide_wave_gif(patch_path, info, out_path):
    """クリーン背景パッチの上に、section.vue と同一仕様の24本波形ループGIFを描画する。"""
    base = Image.open(patch_path).convert("RGBA")
    w, h = base.size
    pad = info.get("pad", 4)
    col = hex_to_rgb(info["accent"])
    ss = 2
    base_hi = base.resize((w * ss, h * ss), Image.LANCZOS)
    frames = []
    for f in range(FRAMES):
        t = f / FRAMES
        im = base_hi.copy()
        ov = Image.new("RGBA", (w * ss, h * ss), (0, 0, 0, 0))
        d = ImageDraw.Draw(ov)
        bottom_y = h - pad
        for i in range(1, 25):
            base_h = 14 + ((i * 37) % 30)
            delay = (i % 4) * 0.25
            ph = (t - delay) % 1.0
            scale_y = 0.675 + 0.325 * math.cos(2 * math.pi * ph)
            bh = max(4.0, base_h * scale_y)
            x0 = pad + (i - 1) * 12
            y0 = bottom_y - bh
            d.rounded_rectangle(
                [int(round(x0 * ss)), int(round(y0 * ss)), int(round((x0 + 6) * ss)), int(round(bottom_y * ss))],
                radius=3 * ss,
                fill=col + (185,),
            )
        comp = Image.alpha_composite(im, ov).convert("RGB").resize((w, h), Image.LANCZOS)
        frames.append(comp)
    save_seamless_gif(frames, out_path, colors=64)


def make_slide_beat_gif(patch_path, info, out_path):
    """クリーン背景パッチの上に、Stage.vue と同一仕様の拍の点ループGIFを描画する。"""
    base = Image.open(patch_path).convert("RGBA")
    w, h = base.size
    cx, cy = info["cx"], info["cy"]
    col = hex_to_rgb(info["accent"])
    ss = 2
    base_hi = base.resize((w * ss, h * ss), Image.LANCZOS)
    frames = []
    for f in range(FRAMES):
        t = f / FRAMES
        im = base_hi.copy()
        ov = Image.new("RGBA", (w * ss, h * ss), (0, 0, 0, 0))
        d = ImageDraw.Draw(ov)
        if t < 0.6:
            u = t / 0.6
            ease_out = 1 - (1 - u) ** 2
            scale = 1.6 - 0.6 * ease_out
            ring_r = 4.0 + 10.0 * ease_out
            ring_a = int(round(165 * (1 - ease_out)))
            if ring_a > 8:
                d.ellipse(
                    [
                        int(round((cx - ring_r) * ss)),
                        int(round((cy - ring_r) * ss)),
                        int(round((cx + ring_r) * ss)),
                        int(round((cy + ring_r) * ss)),
                    ],
                    outline=col + (ring_a,),
                    width=2 * ss,
                )
        else:
            scale = 1.0
        r = 4.0 * scale
        d.ellipse(
            [
                int(round((cx - r) * ss)),
                int(round((cy - r) * ss)),
                int(round((cx + r) * ss)),
                int(round((cy + r) * ss)),
            ],
            fill=col + (255,),
        )
        comp = Image.alpha_composite(im, ov).convert("RGB").resize((w, h), Image.LANCZOS)
        frames.append(comp)
    save_seamless_gif(frames, out_path, colors=64)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--mode", choices=("loop", "once"), default="loop", help="loop=常時ループGIF, once=クリック時のみ1回再生")
    parser.add_argument("--out", default="", help="出力ファイル名（省略時はモードに応じて自動決定）")
    parser.add_argument("--slides", default="slides.md", help="入力の Slidev Markdown ファイル")
    parser.add_argument("--suffix", default="", help="派生版サフィックス（例: origin -> docs/origin/, notes_origin.json）")
    args = parser.parse_args()

    os.chdir(ROOT)
    docs_dir = os.path.join("docs", args.suffix) if args.suffix else "docs"
    notes_path = f"notes_{args.suffix}.json" if args.suffix else "notes.json"
    md = open(args.slides, encoding="utf-8").read()
    notes = json.load(open(notes_path, encoding="utf-8"))
    media_boxes = json.load(open(os.path.join(docs_dir, "media_boxes.json"), encoding="utf-8"))
    anim_boxes = json.load(open(os.path.join(docs_dir, "anim_boxes.json"), encoding="utf-8"))
    slide_blocks = re.split(r"(?<=-->)\s*(?=\n---)", md)
    assert len(slide_blocks) == len(notes), f"slide_blocks ({len(slide_blocks)}) != notes ({len(notes)})"
    loop_map = {}
    loop_map_path = os.path.join(docs_dir, "loop_map.json")
    if os.path.exists(loop_map_path):
        loop_map = json.load(open(loop_map_path, encoding="utf-8"))
    m_exp = re.search(r'exportFilename:\s*"([^"]+)"', md)
    export_base = m_exp.group(1) if m_exp else "presentation"

    prs = Presentation()
    prs.slide_width = Emu(int(1280 * EMU))
    prs.slide_height = Emu(int(720 * EMU))
    blank = prs.slide_layouts[6]

    bg_dir = os.path.join(docs_dir, "pptx_bg")
    anim_dir = os.path.join(docs_dir, "pptx_anim")
    still_dir = os.path.join(docs_dir, "pptx_still_play")
    audit_dir = os.path.join(docs_dir, "audit_slides")
    patch_dir = os.path.join(docs_dir, "pptx_patches")
    os.makedirs(bg_dir, exist_ok=True)
    os.makedirs(anim_dir, exist_ok=True)
    os.makedirs(still_dir, exist_ok=True)

    wave_cnt = 0
    beat_cnt = 0
    once_cnt = 0

    for i in range(1, len(notes) + 1):
        png_path = os.path.join(audit_dir, f"{i}.png")
        if not os.path.exists(png_path):
            png_path = os.path.join(audit_dir, f"{i:02d}.png")
        jpg_path = os.path.join(bg_dir, f"{i:02d}.jpg")
        Image.open(png_path).convert("RGB").save(jpg_path, quality=92)

        slide = prs.slides.add_slide(blank)
        bg = slide.shapes.add_picture(jpg_path, 0, 0, prs.slide_width, prs.slide_height)
        bg.name = "slidev-background"
        bg._element.xpath(".//p:cNvPr")[0].set("descr", "スライドの背景と文字")

        block = slide_blocks[i - 1] if i - 1 < len(slide_blocks) else ""
        m_g1 = re.search(r'gif:\s*"?([^\s"]+)"?', block)
        m_g2 = re.search(r'gif2:\s*"?([^\s"]+)"?', block)
        m_alt = re.search(r'alt:\s*"([^"]*)"', block)
        g1_file = m_g1.group(1) if m_g1 else None
        g2_file = m_g2.group(1) if m_g2 else None
        alt_text = m_alt.group(1) if m_alt else ""

        click_spids = []
        # 動く図解 GIF / プレイ動画
        for m in media_boxes.get(str(i), []):
            x, y, w, h = (Emu(int(round(v * EMU))) for v in (m["x"], m["y"], m["w"], m["h"]))
            if m["kind"] == "gif":
                first_gif = g1_file or m["file"]
                if args.mode == "once":
                    # 1) 下に最初のコマ静止画（右下▶マーク付き）を常時表示
                    stem = os.path.splitext(first_gif)[0]
                    still_src = os.path.join("public", "gif_still", f"{stem}.png")
                    still_badge = os.path.join(still_dir, f"{stem}.png")
                    make_still_with_play_badge(still_src, still_badge)
                    st_pic = slide.shapes.add_picture(still_badge, x, y, w, h)
                    st_pic.name = "gif-still"
                    st_pic._element.xpath(".//p:cNvPr")[0].set("descr", alt_text)

                    # 2) 1クリック目（前半または単一）の gif_once
                    gpath1 = os.path.join("public", "gif_once", first_gif)
                    pic1 = slide.shapes.add_picture(gpath1, x, y, w, h)
                    pic1.name = "gif-once-1" if g2_file else "gif-once"
                    pic1._element.xpath(".//p:cNvPr")[0].set("descr", alt_text)
                    click_spids.append(pic1.shape_id)
                    once_cnt += 1

                    # 3) 比較GIFの2クリック目（後半）の gif_once
                    if g2_file:
                        gpath2 = os.path.join("public", "gif_once", g2_file)
                        pic2 = slide.shapes.add_picture(gpath2, x, y, w, h)
                        pic2.name = "gif-once-2"
                        pic2._element.xpath(".//p:cNvPr")[0].set("descr", alt_text)
                        click_spids.append(pic2.shape_id)
                        once_cnt += 1
                else:
                    loop_file = resolve_loop_gif(first_gif, loop_map)
                    gpath = os.path.join("public", "gif", loop_file)
                    pic = slide.shapes.add_picture(gpath, x, y, w, h)
                    pic.name = "gif"
                    pic._element.xpath(".//p:cNvPr")[0].set("descr", alt_text)
            elif m["kind"] == "video":
                vfile = m.get("file", "gameplay.mp4")
                vpath = os.path.join("public", "video", vfile)
                stem = os.path.splitext(vfile)[0]
                ppath = os.path.join("public", "video", f"{stem}_poster.jpg")
                if not os.path.exists(ppath):
                    ppath = None
                mv = slide.shapes.add_movie(vpath, x, y, w, h, poster_frame_image=ppath, mime_type="video/mp4")
                mv.name = "gameplay-video"

        # 扉の波形（section-wave）・下の帯の拍の点（beat-dot）ループ GIF
        an = anim_boxes.get(str(i), {})
        if "wave" in an:
            bx = an["wave"]
            out_gif = os.path.join(anim_dir, f"{i:02d}_wave.gif")
            make_slide_wave_gif(os.path.join(patch_dir, f"{i}_wave.png"), bx, out_gif)
            g = slide.shapes.add_picture(out_gif, *(Emu(int(round(bx[c] * EMU))) for c in ("x", "y", "w", "h")))
            g.name = "section-wave"
            g._element.xpath(".//p:cNvPr")[0].set("descr", "扉の波形アニメーション")
            wave_cnt += 1
        if "beat" in an:
            bx = an["beat"]
            out_gif = os.path.join(anim_dir, f"{i:02d}_beat.gif")
            make_slide_beat_gif(os.path.join(patch_dir, f"{i}_beat.png"), bx, out_gif)
            g = slide.shapes.add_picture(out_gif, *(Emu(int(round(bx[c] * EMU))) for c in ("x", "y", "w", "h")))
            g.name = "beat-dot"
            g._element.xpath(".//p:cNvPr")[0].set("descr", "拍の点のアニメーション")
            beat_cnt += 1

        # ワンタイム式のクリック再生アニメーション（<p:timing>）を先に配置
        if click_spids:
            add_click_appear_timing(slide, click_spids)

        # 画面切り替え（<p:transition> は必ず <p:timing> の前に配置する）
        is_fade = (i == 1) or (i == len(notes)) or bool(re.search(r'layout:\s*"?section"?', block))
        tr = etree.Element(f"{{{PNS}}}transition")
        tr.set("spd", "med")
        if is_fade:
            etree.SubElement(tr, f"{{{PNS}}}fade")
        else:
            etree.SubElement(tr, f"{{{PNS}}}push").set("dir", "l")
        root = slide._element
        tm = root.find(f"{{{PNS}}}timing")
        if tm is not None:
            tm.addprevious(tr)
        else:
            root.append(tr)

        slide.notes_slide.notes_text_frame.text = notes[i - 1]

    out = args.out or (f"{export_base}_ワンタイムGIF.pptx" if args.mode == "once" else f"{export_base}.pptx")
    prs.save(out)
    print(f"saved {out} ({os.path.getsize(out):,} bytes, {len(notes)} slides, waves={wave_cnt}, beats={beat_cnt}, once_gifs={once_cnt})")


if __name__ == "__main__":
    main()
