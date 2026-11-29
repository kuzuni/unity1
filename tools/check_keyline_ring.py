#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
check_keyline_ring.py — «둥근 틀의 키라인 고리가 한 바퀴 끊김 없이 도는가» 를 기하 없이 재는 자.

T33 99회차가 손으로 굴린 **번지기 잣대**(결정 952·953)를 **다시 쓸 수 있는 자**로 세운 것이다(T551 2회차).
재는 길은 이렇다 — 틀 밖에서 «밝은 길» 로 번져 **틀 안에 닿으면 고리가 끊긴 것**이다. 반지름·테 두께·
모서리 호를 하나도 안 쓰므로 결정 951 의 덫(«이름이 틀리면 없는 것을 찾는다»)을 아예 안 밟는다.

문턱을 손으로 고르지 않는다 — 대신 **병목 밝기**를 낸다:
  B = (틀 밖 → 틀 안) 모든 길 가운데 «가장 어두운 화소가 가장 밝은» 길의 그 값.
  곧 문턱 T 로 «T 이상이면 밝다» 를 잡았을 때 **안쪽이 닿는 것은 T ≤ B 일 때뿐**이다.
  B 가 낮으면(어두운 고리가 길을 완전히 막는다) 봉해진 것이고, B 가 바탕 밝기에 가까우면 뻥 뚫린 것이다.
문턱 대신 수 하나가 나오므로 «문턱 운» 으로 받은 ✅ 가 안 생긴다.

⚠ **이음 갈래는 문턱과 똑같은 매개변수다(결정 952)** — 그래서 4이음·8이음을 **둘 다** 낸다. 그런데
   둘을 나란히 적는 것만으로는 모자라다는 것이 T551 2회차 실측이다:
   **1화소 두께의 둥근 모서리는 «계단» 이라 8이음으로 **언제나** 샌다**(디지털 위상의 기본 — 8이음 번지기를
   막으려면 장벽이 4이음이어야 하는데 1화소 대각 계단은 4이음이 아니다). 그러니 샷에서 키라인이
   **2화소 미만**이면 8이음 값은 «결함» 이 아니라 **구조상 ⛔** 이고, 이 자는 그 자리를 ⛔ 가 아니라
   **«못 쟀다»** 로 낸다(결정 953 ⓐ — 전제가 깨진 자리를 통과로도 실패로도 적지 않는다).

용법:
    python3 tools/check_keyline_ring.py <샷.png> [--cell-min 18] [--cell-max 45]
    (채점 자 540×960 샷의 아바타 고르기 칸은 52화소쯤이라 `--cell-max 80` 이 필요하다 — T551 3회차 실측)
    python3 tools/check_keyline_ring.py --self-test
나가는 값: 0 = 알렸다(이 자는 report 다 · 샷은 회차마다 다르고 «못 쟀다» 가 흔하다) · 2 = 자가 고장났다.
"""

import heapq
import itertools
import struct
import sys
import zlib
from collections import deque

# ── PNG 판독(의존성 0 · ui_score.py 와 같은 길) ──────────────────────────────
def png_rgb(path):
    d = open(path, "rb").read()
    if d[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError("PNG 가 아니다: " + path)
    pos, idat, w, h, depth, ct, inter = 8, [], 0, 0, 0, 0, 0
    while pos < len(d):
        (ln,) = struct.unpack(">I", d[pos:pos + 4])
        typ = d[pos + 4:pos + 8]
        body = d[pos + 8:pos + 8 + ln]
        if typ == b"IHDR":
            w, h, depth, ct, _, _, inter = struct.unpack(">IIBBBBB", body)
        elif typ == b"IDAT":
            idat.append(body)
        elif typ == b"IEND":
            break
        pos += 12 + ln
    if depth != 8 or inter != 0:
        raise ValueError("8비트 · 비인터레이스 PNG 만 읽는다: " + path)
    ch = {0: 1, 2: 3, 4: 2, 6: 4}.get(ct)
    if ch is None:
        raise ValueError("모르는 색 종류 %d: %s" % (ct, path))
    raw = zlib.decompress(b"".join(idat))
    stride = w * ch
    out = bytearray(stride * h)
    prev = bytearray(stride)
    p = 0
    for y in range(h):
        ft = raw[p]; p += 1
        line = bytearray(raw[p:p + stride]); p += stride
        if ft == 1:
            for i in range(ch, stride):
                line[i] = (line[i] + line[i - ch]) & 255
        elif ft == 2:
            for i in range(stride):
                line[i] = (line[i] + prev[i]) & 255
        elif ft == 3:
            for i in range(stride):
                a = line[i - ch] if i >= ch else 0
                line[i] = (line[i] + ((a + prev[i]) >> 1)) & 255
        elif ft == 4:
            for i in range(stride):
                a = line[i - ch] if i >= ch else 0
                b = prev[i]
                c = prev[i - ch] if i >= ch else 0
                pp = a + b - c
                pa, pb, pc = abs(pp - a), abs(pp - b), abs(pp - c)
                pr = a if (pa <= pb and pa <= pc) else (b if pb <= pc else c)
                line[i] = (line[i] + pr) & 255
        out[y * stride:(y + 1) * stride] = line
        prev = line
    lum = bytearray(w * h)
    for i in range(w * h):
        o = i * ch
        if ch <= 2:
            lum[i] = out[o]
        else:
            lum[i] = (2 * out[o] + 5 * out[o + 1] + out[o + 2]) >> 3
    return w, h, lum


# ── 틀 찾기 ────────────────────────────────────────────────────────────────
DARK = 110          # 덩어리를 **찾을** 때만 쓰는 문턱(재는 쪽은 문턱이 없다)

def find_cells(w, h, lum, cmin=18, cmax=45):
    """어두운 8이음 덩어리 가운데 «네모난 고리» 꼴만 고른다 — 자리를 찾는 것뿐이고 판정엔 안 쓴다."""
    dark = [v < DARK for v in lum]
    seen = bytearray(w * h)
    out = []
    for s in range(w * h):
        if not dark[s] or seen[s]:
            continue
        q = deque([s]); seen[s] = 1
        x0 = x1 = s % w; y0 = y1 = s // w; n = 0
        while q:
            i = q.popleft()
            x, y = i % w, i // w
            n += 1
            if x < x0: x0 = x
            if x > x1: x1 = x
            if y < y0: y0 = y
            if y > y1: y1 = y
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    if dx == 0 and dy == 0:
                        continue
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h:
                        j = ny * w + nx
                        if dark[j] and not seen[j]:
                            seen[j] = 1; q.append(j)
        bw, bh = x1 - x0 + 1, y1 - y0 + 1
        if cmin <= bw <= cmax and cmin <= bh <= cmax and abs(bw - bh) <= 3 and n < bw * bh * 0.8:
            out.append((x0, y0, bw, bh))
    return out


def grid_of(cells, tol=2):
    """찾은 상자들 가운데 **고른 간격의 격자**를 이루는 것만 남긴다(외톨이 오검출을 턴다)."""
    if len(cells) < 2:          # 한 칸은 격자가 아니다(외톨이 오검출을 여기서 턴다)
        return []
    def axis(vals):
        vals = sorted(vals)
        groups = [[vals[0]]]
        for v in vals[1:]:
            if v - groups[-1][-1] <= tol:
                groups[-1].append(v)
            else:
                groups.append([v])
        return [sum(g) // len(g) for g in groups]
    cx, cy = axis([c[0] for c in cells]), axis([c[1] for c in cells])
    keep = []
    for c in cells:
        nx = [v for v in cx if abs(v - c[0]) <= tol]
        ny = [v for v in cy if abs(v - c[1]) <= tol]
        if nx and ny:
            keep.append((nx[0], ny[0], c[2], c[3]))
    # 같은 칸 자리에 둘이 들면 큰 쪽만
    best = {}
    for x, y, bw, bh in keep:
        k = (x, y)
        if k not in best or bw * bh > best[k][0] * best[k][1]:
            best[k] = (bw, bh)
    rows = {}
    for (x, y), (bw, bh) in best.items():
        rows.setdefault(y, []).append((x, bw, bh))
    out = []
    for y in sorted(rows):
        if len(rows[y]) < 2:        # 한 칸짜리 «행» 은 격자가 아니다
            continue
        for x, bw, bh in sorted(rows[y]):
            out.append((x, y, bw, bh))
    return out


# ── 재는 자 ────────────────────────────────────────────────────────────────
_tick = itertools.count()

def bottleneck(w, h, lum, box, conn, margin=3, inset=3):
    """틀 밖 테두리 → 틀 안까지 «가장 밝은 길» 의 병목 밝기. 안쪽에 못 닿으면 -1."""
    x0, y0, bw, bh = box
    X0, Y0 = max(0, x0 - margin), max(0, y0 - margin)
    X1, Y1 = min(w - 1, x0 + bw - 1 + margin), min(h - 1, y0 + bh - 1 + margin)
    IX0, IY0 = x0 + inset, y0 + inset
    IX1, IY1 = x0 + bw - 1 - inset, y0 + bh - 1 - inset
    if IX0 > IX1 or IY0 > IY1:
        return -1, 0
    best = {}
    prev = {}
    pq = []
    seed = 0
    def push(x, y, v, pr):
        heapq.heappush(pq, (-v, next(_tick), x, y, pr))
    for x in range(X0, X1 + 1):
        for y in (Y0, Y1):
            v = lum[y * w + x]; seed = max(seed, v); push(x, y, v, None)
    for y in range(Y0, Y1 + 1):
        for x in (X0, X1):
            v = lum[y * w + x]; seed = max(seed, v); push(x, y, v, None)
    nb4 = ((1, 0), (-1, 0), (0, 1), (0, -1))
    nb = nb4 if conn == 4 else nb4 + ((1, 1), (1, -1), (-1, 1), (-1, -1))
    while pq:
        nv, _, x, y, pr = heapq.heappop(pq)
        v = -nv
        if best.get((x, y), -1) >= v:
            continue
        best[(x, y)] = v
        prev[(x, y)] = pr
        if IX0 <= x <= IX1 and IY0 <= y <= IY1:
            path = [(x, y)]
            c = pr
            while c is not None:
                path.append(c); c = prev.get(c)
            return v, seed, path
        for dx, dy in nb:
            nx, ny = x + dx, y + dy
            if X0 <= nx <= X1 and Y0 <= ny <= Y1:
                nvv = min(v, lum[ny * w + nx])
                if best.get((nx, ny), -1) < nvv:
                    push(nx, ny, nvv, (x, y))
    return -1, seed, []


def has_knee(w, lum, path, level):
    """길이 **대각 무릎**을 지나나 — 대각 한 걸음의 두 직교 이웃이 **둘 다** 길보다 어두우면 그 걸음은
    «1화소 계단을 대각으로 비집고 지난 것» 이다. 그런 걸음이 있으면 그 8이음 ⛔ 는 **구멍이 아니라 모서리 호**다
    (디지털 위상: 8이음 번지기를 막으려면 장벽이 4이음이어야 하는데 1화소 대각선은 4이음이 아니다 · 결정 952)."""
    for (ax, ay), (bx, by) in zip(path, path[1:]):
        if ax != bx and ay != by:
            if lum[ay * w + bx] < level and lum[by * w + ax] < level:
                return True
    return False


def ring_px(w, h, lum, box, bg):
    """네 변 한가운데에서 «어두운 화소가 몇 줄 이어지나» — 이 샷에서의 **키라인 두께**(최솟값)."""
    x0, y0, bw, bh = box
    mid = (bg + 255) // 2          # 면(흰)과 바탕 사이 — 그보다 어두우면 «잉크»
    cx, cy = x0 + bw // 2, y0 + bh // 2
    runs = []
    for (sx, sy, dx, dy) in ((cx, y0, 0, 1), (cx, y0 + bh - 1, 0, -1),
                             (x0, cy, 1, 0), (x0 + bw - 1, cy, -1, 0)):
        n = 0
        x, y = sx, sy
        while 0 <= x < w and 0 <= y < h and n < 8 and lum[y * w + x] < mid:
            n += 1; x += dx; y += dy
        runs.append(n)
    return min(runs), runs


def verdict(b, bg):
    if b < 0:
        return "✅", "봉해졌다(안쪽에 아예 못 닿는다)"
    r = b / float(max(1, bg))
    if r <= 0.45:
        return "✅", "봉해졌다(병목 %d = 바탕의 %d%%)" % (b, round(r * 100))
    if r >= 0.85:
        return "⛔", "샌다(병목 %d = 바탕의 %d%% — 바탕 밝기 그대로 들어온다)" % (b, round(r * 100))
    return "⚠", "못 쟀다(병목 %d = 바탕의 %d%% — 봉함도 구멍도 아니다)" % (b, round(r * 100))


def report(path, cmin=18, cmax=45):
    w, h, lum = png_rgb(path)
    cells = grid_of(find_cells(w, h, lum, cmin, cmax))
    print("· %s %dx%d — 격자 칸 **%d개**" % (path, w, h, len(cells)))
    if not cells:
        print("  ⚠ 못 쟀다 — «흰 면 + 어두운 테» 꼴의 격자를 못 찾았다(칸 크기 %d~%d 화소로 찾는다)." % (cmin, cmax))
        return
    bg = max(lum[(cells[0][1] - 3) * w + max(0, cells[0][0] - 3)], 1)
    thin = 0
    tally = {"✅": 0, "⛔": 0, "⚠": 0}
    worst4 = -1
    for i, box in enumerate(cells):
        t, runs = ring_px(w, h, lum, box, bg)
        b4, seed, p4 = bottleneck(w, h, lum, box, 4)
        b8, _, p8 = bottleneck(w, h, lum, box, 8)
        if seed < 140:
            print("  ⚠ 칸%02d %s — 못 쟀다(바탕이 어둡다 · 씨앗 최대 %d · 결정 953)" % (i + 1, box, seed))
            tally["⚠"] += 1
            continue
        m, why = verdict(b4, bg)
        tally[m] += 1
        worst4 = max(worst4, b4)
        m8, w8 = verdict(b8, bg)
        if m8 == "⛔" and has_knee(w, lum, p8, b8):
            thin += 1
            eight = ("8이음 **못 쟀다**(길이 **대각 무릎**을 지난다 — 둥근 모서리의 1화소 계단은 "
                     "8이음을 구조상 못 막는다 · 이 칸 변 두께 %d화소)" % t)
        else:
            eight = "8이음 %s %s" % (m8, w8)
        print("  %s 칸%02d (%d,%d %dx%d) 4이음 %s · %s" % (m, i + 1, box[0], box[1], box[2], box[3], why, eight))
    print("  ⇒ 4이음: ✅ %d · ⛔ %d · ⚠ %d · 바탕 %d · 최악 병목 %d" % (tally["✅"], tally["⛔"], tally["⚠"], bg, worst4))
    if thin:
        print("  ⚑ 칸 %d개에서 8이음 갈래가 **대각 무릎**에 막혔다 — 그 ⛔ 는 결함이 아니라 둥근 모서리의 계단이다(결정 952 의 전제)." % thin)
        print("    고치는 길은 자가 아니라 **샷**이다: 같은 화면을 채점 해상도(540×960 · 앱 상자가 폭을 꽉 채운다)로 찍으면 키라인이 2화소가 된다.")


# ── 자기 검사 ──────────────────────────────────────────────────────────────
def _png(w, h, px):
    raw = bytearray()
    for y in range(h):
        raw.append(0)
        raw += px[y * w * 3:(y + 1) * w * 3]
    def ck(t, b):
        return struct.pack(">I", len(b)) + t + b + struct.pack(">I", zlib.crc32(t + b) & 0xFFFFFFFF)
    return (b"\x89PNG\r\n\x1a\n" + ck(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
            + ck(b"IDAT", zlib.compress(bytes(raw), 6)) + ck(b"IEND", b""))


def _tile(w, h, cells, side, pitch, ox, oy, line, holes=(), round_=False):
    """합성 그림: 밝은 바탕 위에 «어두운 테 + 흰 면» 칸 여럿. holes 는 (칸번호, 변) 으로 테를 뚫는다."""
    px = bytearray([250] * (w * h * 3))
    def put(x, y, v):
        if 0 <= x < w and 0 <= y < h:
            o = (y * w + x) * 3
            px[o] = px[o + 1] = px[o + 2] = v
    for n, (cx, cy) in enumerate(cells):
        x0, y0 = ox + cx * pitch, oy + cy * pitch
        for yy in range(side):
            for xx in range(side):
                edge = xx < line or yy < line or xx >= side - line or yy >= side - line
                put(x0 + xx, y0 + yy, 0 if edge else 255)
        if round_:                        # 모서리를 깎는다 — 진짜 화면의 둥근 호가 이 «계단» 이다
            for yy in range(line + 1):
                for xx in range(line + 1):
                    if xx + yy < line:
                        put(x0 + xx, y0 + yy, 250); put(x0 + side - 1 - xx, y0 + yy, 250)
                        put(x0 + xx, y0 + side - 1 - yy, 250); put(x0 + side - 1 - xx, y0 + side - 1 - yy, 250)
        for (hn, side_name) in holes:
            if hn != n:
                continue
            for k in range(side // 2 - 1, side // 2 + 2):
                for d in range(line):
                    if side_name == "top": put(x0 + k, y0 + d, 255)
                    elif side_name == "right": put(x0 + side - 1 - d, y0 + k, 255)
    return _png(w, h, px)


def self_test():
    import os, tempfile
    cells = [(0, 0), (1, 0), (0, 1), (1, 1)]
    ok = fail = 0
    def chk(name, got, want):
        nonlocal ok, fail
        if got == want:
            ok += 1
        else:
            fail += 1
            print("  ✗ %s — 얻음 %r · 바람 %r" % (name, got, want))
    tmp = tempfile.mkdtemp(prefix="keyline-")
    def load(blob, nm):
        p = os.path.join(tmp, nm)
        open(p, "wb").write(blob)
        return png_rgb(p)

    # ⑴ 성한 두 화소 테 — 네 칸을 다 찾고 네 칸 다 ✅(4이음·8이음 둘 다)
    w, h = 80, 80
    W, H, L = load(_tile(w, h, cells, 24, 30, 6, 6, 2), "ok.png")
    g = grid_of(find_cells(W, H, L))
    chk("성한 그림 · 칸 수", len(g), 4)
    bg = 250
    chk("성한 그림 · 두께", ring_px(W, H, L, g[0], bg)[0], 2)
    chk("성한 그림 · 4이음 ✅", verdict(bottleneck(W, H, L, g[0], 4)[0], bg)[0], "✅")
    chk("성한 그림 · 8이음 ✅", verdict(bottleneck(W, H, L, g[0], 8)[0], bg)[0], "✅")

    # ⑵ 오른 변을 3화소 뚫으면 **4이음·8이음 둘 다** ⛔ (결정 952 의 첫 갈래)
    W, H, L = load(_tile(w, h, cells, 24, 30, 6, 6, 2, holes=[(0, "right")]), "hole.png")
    g2 = grid_of(find_cells(W, H, L))
    b4, _, _ = bottleneck(W, H, L, g2[0], 4)
    b8, _, p8 = bottleneck(W, H, L, g2[0], 8)
    chk("오른 변 구멍 · 4이음 ⛔", verdict(b4, bg)[0], "⛔")
    chk("오른 변 구멍 · 8이음 ⛔", verdict(b8, bg)[0], "⛔")
    chk("성한 칸은 그대로 ✅", verdict(bottleneck(W, H, L, g2[1], 4)[0], bg)[0], "✅")
    chk("진짜 구멍은 **무릎이 아니다**", has_knee(W, L, p8, b8), False)

    # ⑶ 한 화소 테 — 8이음은 **구조상** 샌다(모서리 계단) · 그래서 자는 그 갈래를 «못 쟀다» 로 내야 한다
    W, H, L = load(_tile(w, h, cells, 24, 30, 6, 6, 1, round_=True), "thin.png")
    g3 = grid_of(find_cells(W, H, L))
    chk("한 화소 테 · 두께", ring_px(W, H, L, g3[0], bg)[0], 1)
    chk("한 화소 테 · 4이음은 여전히 ✅", verdict(bottleneck(W, H, L, g3[0], 4)[0], bg)[0], "✅")
    b8t, _, p8t = bottleneck(W, H, L, g3[0], 8)
    chk("한 화소 테 · 8이음은 샌다", verdict(b8t, bg)[0], "⛔")
    chk("그 샘은 **대각 무릎**이다(구멍이 아니다)", has_knee(W, L, p8t, b8t), True)

    # ⑷ 병목은 **문턱이 없는 수**다 — 구멍을 반쯤 어둡게 뚫으면 ⚠(«못 쟀다») 로 갈린다
    W, H, L = load(_tile(w, h, cells, 24, 30, 6, 6, 2, holes=[(0, "top")]), "half.png")
    g4 = grid_of(find_cells(W, H, L))
    x0, y0, bw, bh = g4[0]
    for k in range(bw // 2 - 1, bw // 2 + 2):      # 뚫은 자리를 중간 밝기로 덮는다
        for d in range(2):
            i = (y0 + d) * W + x0 + k
            L[i] = 160
    chk("반쯤 어두운 구멍 · ⚠ 못 쟀다", verdict(bottleneck(W, H, L, g4[0], 4)[0], bg)[0], "⚠")

    # ⑸ 바탕이 어두우면 씨앗이 어둡다 — 전제가 깨진 자리다(결정 953 ⓐ)
    W, H, L = load(_tile(w, h, cells, 24, 30, 6, 6, 2), "darkbg.png")
    for i in range(W * H):
        if L[i] == 250:
            L[i] = 30
    chk("어두운 바탕 · 씨앗이 어둡다", bottleneck(W, H, L, g[0], 4)[1] < 140, True)

    # ⑹ 격자가 아니면 안 센다 — 외톨이 하나는 턴다
    chk("외톨이는 격자가 아니다", grid_of([(5, 5, 24, 24)]), [])
    chk("두 칸 한 행은 격자다", len(grid_of([(5, 5, 24, 24), (35, 5, 24, 24)])), 2)

    # ⑺ 판정 경계 — 비율 0.45 / 0.85
    chk("경계 아래는 ✅", verdict(112, 250)[0], "✅")
    chk("경계 위는 ⚠", verdict(113, 250)[0], "⚠")
    chk("많이 밝으면 ⛔", verdict(213, 250)[0], "⛔")
    chk("안 닿으면 ✅", verdict(-1, 250)[0], "✅")

    # ⑻ T551 3회차 — 매개변수의 **값**을 샷 길로 읽지 않는다(그 버릇이 rc 1 을 만들었다)
    chk("cell-max 의 수는 길이 아니다", parse_args(["x", "a.png", "--cell-max", "80"])[0], ["a.png"])
    chk("cell-min·cell-max 를 둘 다 읽는다",
        parse_args(["x", "a.png", "--cell-min", "30", "--cell-max", "80"])[1:3], (30, 80))
    chk("수가 없으면 탈 말", parse_args(["x", "a.png", "--cell-min"])[3] is not None, True)
    chk("수가 아니면 탈 말", parse_args(["x", "--cell-min", "열", "a.png"])[3] is not None, True)

    print("%s check_keyline_ring --self-test: %d칸 통과 · %d칸 실패" % ("✓" if not fail else "✗", ok, fail))
    return 0 if not fail else 2


def parse_args(argv):
    """argv → (샷 목록, cell-min, cell-max, 탈 말). T551 3회차 — **값을 길로 읽던 버릇**을 고친 자리.

    고치기 전에는 길을 «`--` 로 시작하지 않는 것 전부» 로 골라서 `--cell-max 80` 의 **80 까지 길로 담았다** —
    그래서 샷 하나를 제대로 재고 나서 `FileNotFoundError: '80'` 으로 **역추적을 토하고 rc 1 로 죽었다**(실측: 3회차가
    새 540×960 샷에 `--cell-min 30 --cell-max 80` 으로 돌린 그 자리). 보고가 다 나온 뒤라 **눈에는 다 돈 것처럼 보이는데
    rc 는 1** 이라 더 나쁘다 — 게이트가 이 자를 «report» 로 부르는 날이 오면 조용히 빨개진다.
    """
    cmin = cmax = None
    paths = []
    i = 1
    while i < len(argv):
        a = argv[i]
        if a in ("--cell-min", "--cell-max"):
            if i + 1 >= len(argv):
                return [], None, None, "%s 뒤에 수가 없다" % a
            try:
                v = int(argv[i + 1])
            except ValueError:
                return [], None, None, "%s 의 값이 수가 아니다: %s" % (a, argv[i + 1])
            if a == "--cell-min":
                cmin = v
            else:
                cmax = v
            i += 2
            continue
        if a.startswith("--"):
            i += 1
            continue
        paths.append(a)
        i += 1
    return paths, cmin, cmax, None


def main(argv):
    if "--self-test" in argv:
        return self_test()
    args, cmin, cmax, err = parse_args(argv)
    if err:
        print("⚠ %s" % err)
        return 2
    if not args:
        print(__doc__.strip())
        return 0
    for p in args:
        report(p, cmin or 18, cmax or 45)
    print("✓ check_keyline_ring: 알렸다(보고 전용 · rc 0)")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
