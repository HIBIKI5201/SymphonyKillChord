"""GIFとスライドの「情報量」と「視線の散らばり」を数値にする（numpy+PILのみで動作）。

使い方:
  python infoload.py gif <gifのフォルダ> <出力json>
"""
import glob
import json
import os
import re
import sys
from collections import deque
import numpy as np
from PIL import Image, ImageFilter, ImageSequence

BG = np.array([14, 15, 20])
READ_CPS = 653 / 60.0  # 日本語の黙読速度の平均（小林・川嶋 2018）
BUDGET = {
    "chars": 25,
    "text_items": 4,
    "chunks": 5,
    "hues": 3,
    "movers": 1,
    "movers_p95": 2,
    "salient": 2,
    "unreadable": 0,
}


def eff_chars(s):
    s = s.replace(" ", "").replace("\n", "")
    words = re.findall(r"[A-Za-z0-9_.()/+#×-]+", s)
    rest = re.sub(r"[A-Za-z0-9_.()/+#×-]+", "", s)
    return len(rest) + 2 * len(words)


def ink_mask(a):
    return np.abs(a.astype(int) - BG).max(axis=2) > 28


def dilate_mask(m, radius):
    # PIL MaxFilter による高速2D膨張（1/8縮小空間で高速化）
    im = Image.fromarray((m.astype(np.uint8) * 255))
    scale = 8
    w, h = im.size
    small = im.resize((max(1, w // scale), max(1, h // scale)), Image.NEAREST)
    r_s = max(1, int(round(radius / scale)))
    k = r_s * 2 + 1
    dil = small.filter(ImageFilter.MaxFilter(k))
    return np.asarray(dil) > 0, np.asarray(small) > 0


def label_components(mask):
    h, w = mask.shape
    lab = np.zeros((h, w), dtype=np.int32)
    cur = 0
    ys, xs = np.nonzero(mask)
    for y, x in zip(ys.tolist(), xs.tolist()):
        if lab[y, x] != 0:
            continue
        cur += 1
        q = deque([(y, x)])
        lab[y, x] = cur
        while q:
            cy, cx = q.popleft()
            if cy > 0 and mask[cy - 1, cx] and lab[cy - 1, cx] == 0:
                lab[cy - 1, cx] = cur
                q.append((cy - 1, cx))
            if cy + 1 < h and mask[cy + 1, cx] and lab[cy + 1, cx] == 0:
                lab[cy + 1, cx] = cur
                q.append((cy + 1, cx))
            if cx > 0 and mask[cy, cx - 1] and lab[cy, cx - 1] == 0:
                lab[cy, cx - 1] = cur
                q.append((cy, cx - 1))
            if cx + 1 < w and mask[cy, cx + 1] and lab[cy, cx + 1] == 0:
                lab[cy, cx + 1] = cur
                q.append((cy, cx + 1))
    return lab, cur


def count_chunks(a, radius=14):
    m = ink_mask(a)
    dil, small = dilate_mask(m, radius)
    lab, n = label_components(dil)
    if n == 0:
        return 0
    cnt = 0
    for idx in range(1, n + 1):
        if int(small[lab == idx].sum()) >= 3:
            cnt += 1
    return cnt


def count_hues(a):
    f = a.astype(float) / 255
    mx, mn = f.max(axis=2), f.min(axis=2)
    sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    m = (sat > 0.4) & (mx > 0.35)
    if m.sum() == 0:
        return 0
    r, g, b = f[..., 0][m], f[..., 1][m], f[..., 2][m]
    h = (np.degrees(np.arctan2(np.sqrt(3) * (g - b), 2 * r - g - b)) + 360) % 360
    hist, _ = np.histogram(h, bins=12, range=(0, 360))
    return int((hist > max(400, 0.04 * m.sum())).sum())


def box_blur_3x3(arr):
    p = np.pad(arr, 1, mode="edge")
    return (
        p[:-2, :-2] + p[:-2, 1:-1] + p[:-2, 2:]
        + p[1:-1, :-2] + p[1:-1, 1:-1] + p[1:-1, 2:]
        + p[2:, :-2] + p[2:, 1:-1] + p[2:, 2:]
    ) / 9.0


def saliency(a):
    img = Image.fromarray(a).convert("L")
    w = 128
    h = max(1, int(img.height * w / img.width))
    g = np.asarray(img.resize((w, h), Image.BILINEAR), dtype=float)
    F = np.fft.fft2(g)
    logA = np.log(np.abs(F) + 1e-9)
    R = logA - box_blur_3x3(logA)
    S = np.abs(np.fft.ifft2(np.exp(R + 1j * np.angle(F)))) ** 2
    s_im = Image.fromarray((S / (S.max() + 1e-12) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3))
    S2 = np.asarray(s_im, dtype=float)
    return S2 / (S2.max() + 1e-12)


def count_salient(a):
    S = saliency(a)
    _, n = label_components(S > 0.5)
    return int(n), S


def count_movers(a, b, radius=10):
    d = np.abs(a.astype(int) - b.astype(int)).max(axis=2) > 30
    if d.sum() < 30:
        return 0
    dil, small = dilate_mask(d, radius)
    lab, n = label_components(dil)
    cnt = 0
    for idx in range(1, n + 1):
        if int(small[lab == idx].sum()) >= 2:
            cnt += 1
    return cnt


def load_gif(path):
    im = Image.open(path)
    frames, durs = [], []
    for f in ImageSequence.Iterator(im):
        frames.append(np.asarray(f.convert("RGB")))
        durs.append(f.info.get("duration", 50))
    return frames, durs


def measure_gif(path):
    frames, durs = load_gif(path)
    side = os.path.splitext(path)[0] + ".texts.json"
    texts = None
    if os.path.exists(side):
        log = json.load(open(side, encoding="utf-8"))
        texts = log["frames"]
        fps = log["fps"]
    per = {"chunks": [], "hues": [], "salient": [], "movers": []}
    step = max(1, len(frames) // 30)
    for i in range(0, len(frames), step):
        a = frames[i]
        per["chunks"].append(count_chunks(a))
        per["hues"].append(count_hues(a))
        per["salient"].append(count_salient(a)[0])
    mstep = max(1, len(frames) // 60)
    for i in range(mstep, len(frames), mstep):
        per["movers"].append(count_movers(frames[i - mstep], frames[i]))
    mv = [m for m in per["movers"] if m > 0] or [0]
    res = {
        "frames": len(frames),
        "seconds": round(sum(durs) / 1000, 1),
        "chunks": float(np.percentile(per["chunks"], 90)),
        "hues": float(np.percentile(per["hues"], 90)),
        "salient": float(np.percentile(per["salient"], 90)),
        "movers": float(np.median(mv)),
        "movers_p95": float(np.percentile(mv, 95)),
    }
    if texts is not None:
        chars = [sum(eff_chars(t["s"]) for t in fr) for fr in texts]
        items = [len(fr) for fr in texts]
        res["chars"] = float(np.percentile(chars, 90))
        res["text_items"] = float(np.percentile(items, 90))
        norm = lambda x: re.sub(r"[0-9]", "#", x)
        unreadable = set()
        run = {}
        for fr in texts + [[]]:
            cur = {norm(t["s"]) for t in fr}
            for s in list(run):
                if s not in cur:
                    need = len(s.replace(" ", "")) / READ_CPS
                    if run[s] * (1000 / fps) / 1000 < need * 0.8 and len(s) > 3:
                        unreadable.add(s)
                    del run[s]
            for s in cur:
                run[s] = run.get(s, 0) + 1
        res["unreadable"] = len(unreadable)
        res["unreadable_list"] = sorted(unreadable)[:8]
    res["load_index"] = load_index(res)
    return res


def load_index(res):
    keys = [k for k in ("chars", "text_items", "chunks", "hues", "movers", "salient") if k in res]
    return round(float(np.mean([res[k] / BUDGET[k] for k in keys])), 2)


def verdict(res):
    over = []
    for k, b in BUDGET.items():
        if k in res and res[k] > b:
            level = "注意" if res[k] <= max(b * 1.5, b + 1) else "超過"
            over.append(f"{level}:{k} {res[k]:g}>{b}")
    return over


if __name__ == "__main__":
    mode = sys.argv[1]
    if mode == "gif":
        res = {}
        for p in sorted(glob.glob(os.path.join(sys.argv[2], "*.gif"))):
            r = measure_gif(p)
            r["over_budget"] = verdict(r)
            res[os.path.basename(p)] = r
            print(
                f"{os.path.basename(p):28s} 指数{r['load_index']:.2f} "
                f"字{r.get('chars',0):4.1f} 塊{r['chunks']:3.0f} 色{r['hues']:2.0f} 動{r['movers']:2.0f} 読不可{r.get('unreadable',0)} "
                f"判定: {', '.join(r['over_budget']) or 'OK'}"
            )
        json.dump(res, open(sys.argv[3], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
