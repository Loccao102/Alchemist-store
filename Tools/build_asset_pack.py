#!/usr/bin/env python3
"""
Tiny Alchemist Store — Studio 2D Asset Pipeline
Processes high-craft master sheets into WebGL-ready, cleanly alpha-matted,
anti-aliased RGBA PNG sprites under Assets/Resources/TinyAlchemistArt/,
generates 30+ color-harmonized potion bottles from 6 master hand-drawn glass
archetypes, renders crisp 4x-supersampled cel-shaded HUD/UI icons matching the
Twilight Cozy Apothecary Art Bible, bundles Vietnamese-complete Roboto-Bold.ttf,
and outputs checkerboard QA contact sheets for direct visual verification.
"""

import colorsys
import math
import os
import re
import shutil
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(r"e:\Projects\MyG\Game\Alchemist-store")
BRAIN_DIR = Path(r"C:\Users\This PC\.gemini\antigravity\brain\7a21732c-c11f-4b3c-ac9a-d852b28a980e")
SCRATCH_DIR = BRAIN_DIR / "scratch"
MASTER_DIR = ROOT / "Assets" / "Art" / "MasterSheets"
ART_OUT = ROOT / "Assets" / "Art" / "Sprites"
BG_OUT = ROOT / "Assets" / "Resources" / "TinyAlchemistArt" / "Backgrounds"
FONT_OUT = ROOT / "Assets" / "Resources" / "Fonts"

SOURCES = {
    "master_bg_atelier_room": BRAIN_DIR / "master_bg_atelier_room_1795070404716.jpg",
    "master_bg_workbench_table": BRAIN_DIR / "master_bg_workbench_table_final_1795070458016.jpg",
    "master_props_sheet": BRAIN_DIR / "master_props_sheet_1795070456091.jpg",
    "master_table_kit_sheet": BRAIN_DIR / "master_table_kit_sheet_1795070412181.jpg",
    "master_customers_1": BRAIN_DIR / "master_customers_1_1795070449033.jpg",
    "master_customers_2": BRAIN_DIR / "master_customers_2_1795070454479.jpg",
    "master_ingredients_sheet": BRAIN_DIR / "master_ingredients_sheet_v2_1795070471557.jpg",
    "master_potions_sheet": BRAIN_DIR / "master_potions_sheet_1795070453890.jpg",
    "master_extras_sheet": BRAIN_DIR / "master_extras_sheet_1795070492471.jpg",
    "master_ui_frames_sheet": BRAIN_DIR / "master_ui_frames_sheet_1795070500290.jpg",
}

# Canonical Twilight Cozy Apothecary Palette
INK_PLUM = (43, 17, 46, 255)
INK_MUTED = (74, 43, 86, 255)
WOOD_LIGHT = (242, 184, 126, 255)
WOOD_MID = (223, 154, 98, 255)
WOOD_DARK = (140, 75, 56, 255)
LAVENDER = (154, 130, 222, 255)
LAVENDER_LIGHT = (206, 190, 245, 255)
VIOLET_DIM = (110, 84, 179, 255)
CREAM = (255, 249, 236, 255)
CREAM_SHADE = (239, 226, 203, 255)
MAGENTA = (255, 78, 155, 255)
MAGENTA_LIGHT = (255, 168, 213, 255)
GOLD = (255, 210, 77, 255)
GOLD_LIGHT = (255, 240, 160, 255)
GOLD_DEEP = (217, 142, 36, 255)
CRIMSON = (201, 54, 88, 255)
CRIMSON_LIGHT = (238, 108, 138, 255)
EMERALD = (82, 204, 122, 255)
EMERALD_DARK = (46, 146, 84, 255)
WHITE = (255, 255, 255, 255)


def ensure_dirs():
    for d in [
        MASTER_DIR,
        SCRATCH_DIR,
        FONT_OUT,
        BG_OUT,
        ART_OUT / "Props",
        ART_OUT / "Characters",
        ART_OUT / "Icons" / "Ingredients",
        ART_OUT / "Icons" / "Potions",
        ART_OUT / "Icons" / "Weathers",
        ART_OUT / "Icons" / "Relics",
        ART_OUT / "Icons" / "Toys",
        ART_OUT / "UI",
        ART_OUT / "UI" / "Frames",
    ]:
        d.mkdir(parents=True, exist_ok=True)


def extract_alpha_from_white(
    img_rgb: Image.Image,
    bg_threshold: int = 232,
    sat_threshold: int = 26,
    interior_holes: bool = False,
    hole_min_area: int = 45,
    top_only_flood: bool = False,
) -> Image.Image:
    """
    Studio-grade flood-fill white background removal + anti-aliased edge de-matting.
    - Flood-fills pure/near-white background pixels starting from outer borders so
      internal whites (cat fur, skull, parchment, sparkles) stay 100% intact.
    - Optionally punches out enclosed pure-white cavities (for hollow handles/rings).
    - Reconstructs clean anti-aliased dark-plum outer edge pixels against white (zero halo!).
    """
    arr = np.array(img_rgb.convert("RGB"), dtype=np.float32)
    h, w, _ = arr.shape
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    maxc = np.maximum(np.maximum(r, g), b)
    minc = np.minimum(np.minimum(r, g), b)
    sat = maxc - minc
    luma = 0.299 * r + 0.587 * g + 0.114 * b

    # Candidate background pixel: bright and desaturated
    is_bg_cand = (minc >= bg_threshold) & (sat <= sat_threshold)

    bg_mask = np.zeros((h, w), dtype=bool)
    q = deque()

    def seed(y, x):
        if is_bg_cand[y, x] and not bg_mask[y, x]:
            bg_mask[y, x] = True
            q.append((y, x))

    if top_only_flood:
        for x in range(w):
            seed(0, x)
            seed(1, x)
        for y in range(h // 2):
            seed(y, 0)
            seed(y, w - 1)
    else:
        for x in range(w):
            seed(0, x)
            seed(h - 1, x)
        for y in range(h):
            seed(y, 0)
            seed(y, w - 1)

    while q:
        cy, cx = q.popleft()
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not bg_mask[ny, nx] and is_bg_cand[ny, nx]:
                bg_mask[ny, nx] = True
                q.append((ny, nx))

    # Optional enclosed pure-white cavity removal (e.g., cauldron handles, amphora handles, abacus, astrolabe, collar)
    if interior_holes:
        pure_white = (minc >= 242) & (sat <= 16) & (~bg_mask)
        visited = np.zeros((h, w), dtype=bool)
        for y in range(h):
            for x in range(w):
                if pure_white[y, x] and not visited[y, x]:
                    comp = []
                    cq = deque([(y, x)])
                    visited[y, x] = True
                    while cq:
                        cy, cx = cq.popleft()
                        comp.append((cy, cx))
                        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
                            if 0 <= ny < h and 0 <= nx < w and pure_white[ny, nx] and not visited[ny, nx]:
                                visited[ny, nx] = True
                                cq.append((ny, nx))
                    if len(comp) >= hole_min_area:
                        for cy, cx in comp:
                            bg_mask[cy, cx] = True

    alpha = np.where(bg_mask, 0.0, 1.0).astype(np.float32)

    # Expand 2-pixel fringe zone adjacent to background for smooth anti-aliased de-matting
    def dilate_bool(m):
        out = m.copy()
        out[1:, :] |= m[:-1, :]
        out[:-1, :] |= m[1:, :]
        out[:, 1:] |= m[:, :-1]
        out[:, :-1] |= m[:, 1:]
        return out

    ring1 = dilate_bool(bg_mask) & (~bg_mask)
    ring2 = dilate_bool(bg_mask | ring1) & (~bg_mask) & (~ring1)
    fringe = ring1 | ring2

    # Un-premultiply bright anti-aliased outline edge pixels blended against white (255,255,255)
    # Dark plum ink RGB ~ (43, 17, 46), luma ~ 28.
    ink_rgb = np.array([43.0, 17.0, 46.0], dtype=np.float32)
    ink_luma = 28.0

    out_rgb = arr.copy()
    # Any pixel on ring1 that is very bright & desaturated (JPEG halo > 218) becomes cleanly transparent/feathered
    fringe_bright = fringe & (luma > 70.0) & (sat < 55.0)
    if np.any(fringe_bright):
        # Compute ink coverage assuming pixel = a * fg + (1-a) * 255
        cov = np.clip((250.0 - luma) / (250.0 - ink_luma), 0.0, 1.0)
        # Sharpen slightly so interior outline stays crisp while outer AA is silky
        cov = np.where(ring1, np.clip(cov * 1.15 - 0.08, 0.0, 1.0), np.clip(cov * 1.35, 0.0, 1.0))
        mask_idx = fringe_bright & (cov < 0.96)
        alpha[mask_idx] = cov[mask_idx]
        # Recover dark plum RGB cleanly where alpha > 0.05
        safe_a = np.maximum(alpha[mask_idx], 0.08)[:, None]
        recovered = (arr[mask_idx] - (1.0 - safe_a) * 255.0) / safe_a
        # Blend softly toward canonical dark-plum ink on ultra-thin AA pixels to prevent noise specks
        weight_ink = np.clip((0.55 - alpha[mask_idx]) / 0.55, 0.0, 0.85)[:, None]
        recovered = np.clip(recovered, 0.0, 255.0) * (1.0 - weight_ink) + ink_rgb[None, :] * weight_ink
        out_rgb[mask_idx] = np.clip(recovered, 0.0, 255.0)

    # Kill ultra-faint alpha specks (< 4% opacity)
    zero_mask = alpha < 0.04
    alpha[zero_mask] = 0.0
    out_rgb[zero_mask] = 0.0

    rgba = np.dstack([
        np.clip(out_rgb, 0, 255).astype(np.uint8),
        np.clip(alpha * 255.0, 0, 255).astype(np.uint8),
    ])
    return Image.fromarray(rgba)


def trim_and_fit(
    img_rgba: Image.Image,
    target_w: int,
    target_h: int,
    pad_ratio: float = 0.05,
    preserve_aspect: bool = True,
) -> Image.Image:
    """Tightly crops to non-transparent bounding box and fits neatly onto target canvas."""
    arr = np.array(img_rgba)
    ys, xs = np.where(arr[:, :, 3] > 18)
    if len(xs) == 0:
        return Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    x0, x1 = max(0, int(xs.min()) - 2), min(arr.shape[1], int(xs.max()) + 3)
    y0, y1 = max(0, int(ys.min()) - 2), min(arr.shape[0], int(ys.max()) + 3)
    cropped = img_rgba.crop((x0, y0, x1, y1))

    if not preserve_aspect:
        return cropped.resize((target_w, target_h), Image.Resampling.LANCZOS)

    cw, ch = cropped.size
    avail_w = max(1, int(round(target_w * (1.0 - 2 * pad_ratio))))
    avail_h = max(1, int(round(target_h * (1.0 - 2 * pad_ratio))))
    scale = min(avail_w / cw, avail_h / ch)
    nw = max(1, int(round(cw * scale)))
    nh = max(1, int(round(ch * scale)))
    resized = cropped.resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    ox = (target_w - nw) // 2
    oy = (target_h - nh) // 2
    canvas.paste(resized, (ox, oy), resized)
    return canvas


def slice_grid_cell(img: Image.Image, cols: int, rows: int, col: int, row: int, margin_frac: float = 0.01) -> Image.Image:
    w, h = img.size
    cw = w / cols
    ch = h / rows
    mx = int(cw * margin_frac)
    my = int(ch * margin_frac)
    x0 = max(0, int(round(col * cw)) + mx)
    y0 = max(0, int(round(row * ch)) + my)
    x1 = min(w, int(round((col + 1) * cw)) - mx)
    y1 = min(h, int(round((row + 1) * ch)) - my)
    return img.crop((x0, y0, x1, y1))


def recolor_potion_liquid(base_rgba: Image.Image, target_hex: str) -> Image.Image:
    """
    Selectively recolors ONLY the vivid magenta-pink (#FF4FA3) liquid pixels inside
    our 6 hand-drawn master glass bottles to the target recipe liquid color,
    preserving wooden corks, gold trim, lavender glass rims, white specular highlights,
    and thick #2B112E dark-plum outlines 100% untouched!
    """
    tr = int(target_hex[0:2], 16) / 255.0
    tg = int(target_hex[2:4], 16) / 255.0
    tb = int(target_hex[4:6], 16) / 255.0
    th, ts, tv = colorsys.rgb_to_hsv(tr, tg, tb)

    arr = np.array(base_rgba, dtype=np.float32)
    rgb = arr[:, :, :3] / 255.0
    alpha = arr[:, :, 3]

    r, g, b = rgb[:, :, 0], rgb[:, :, 1], rgb[:, :, 2]
    cmax = np.maximum(np.maximum(r, g), b)
    cmin = np.minimum(np.minimum(r, g), b)
    delta = cmax - cmin

    # Compute HSV vectorized
    hue = np.zeros_like(cmax)
    nonzero = delta > 1e-5
    r_max = nonzero & (cmax == r)
    g_max = nonzero & (cmax == g)
    b_max = nonzero & (cmax == b)
    hue[r_max] = ((g[r_max] - b[r_max]) / delta[r_max]) % 6.0
    hue[g_max] = ((b[g_max] - r[g_max]) / delta[g_max]) + 2.0
    hue[b_max] = ((r[b_max] - g[b_max]) / delta[b_max]) + 4.0
    hue = (hue / 6.0) % 1.0  # [0, 1)

    sat = np.where(cmax > 1e-5, delta / np.maximum(cmax, 1e-5), 0.0)
    val = cmax

    # Magenta-pink liquid signature:
    # Hue in [0.83, 1.0] or [0.0, 0.03] (300 deg .. 10 deg), sat >= 0.24, val >= 0.34, r > g + 0.10
    in_pink_hue = (hue >= 0.82) | (hue <= 0.03)
    # Soft feather mask so pink->highlight bubbles blend smoothly without harsh seams
    sat_w = np.clip((sat - 0.18) / 0.20, 0.0, 1.0)
    val_w = np.clip((val - 0.32) / 0.16, 0.0, 1.0)
    rg_w = np.clip((r - g - 0.06) / 0.14, 0.0, 1.0)
    liq_w = np.where(in_pink_hue & (alpha > 15), sat_w * val_w * rg_w, 0.0)

    # Preserve cel shading depth and light bubbles relative to master pink baseline (sat~0.68, val~0.92)
    new_h = np.full_like(hue, th)
    new_s = np.clip(sat * (ts / 0.68), 0.08, 1.0)
    # Keep dark liquid shadows deep & bubble highlights bright
    rel_v = val / 0.92
    new_v = np.clip(tv * (0.35 + 0.65 * rel_v) + np.maximum(0.0, val - 0.90) * 0.6, 0.18, 1.0)

    # Vectorized HSV -> RGB
    h6 = new_h * 6.0
    hi = np.floor(h6).astype(np.int32) % 6
    f = h6 - np.floor(h6)
    p = new_v * (1.0 - new_s)
    q = new_v * (1.0 - f * new_s)
    t = new_v * (1.0 - (1.0 - f) * new_s)

    nr = np.select([hi == 0, hi == 1, hi == 2, hi == 3, hi == 4, hi == 5], [new_v, q, p, p, t, new_v])
    ng = np.select([hi == 0, hi == 1, hi == 2, hi == 3, hi == 4, hi == 5], [t, new_v, new_v, q, p, p])
    nb = np.select([hi == 0, hi == 1, hi == 2, hi == 3, hi == 4, hi == 5], [p, p, t, new_v, new_v, q])

    out_r = r * (1.0 - liq_w) + nr * liq_w
    out_g = g * (1.0 - liq_w) + ng * liq_w
    out_b = b * (1.0 - liq_w) + nb * liq_w

    out = np.dstack([
        np.clip(out_r * 255.0, 0, 255).astype(np.uint8),
        np.clip(out_g * 255.0, 0, 255).astype(np.uint8),
        np.clip(out_b * 255.0, 0, 255).astype(np.uint8),
        alpha.astype(np.uint8),
    ])
    return Image.fromarray(out)


def collect_all_potion_keys():
    """Collects all recipe potion (bottleStyle, HEX) pairs from GameContentDatabase + UI scripts + existing icons."""
    pairs = set()
    # 1. Existing icon filenames (preserves 100% compatibility with current keys)
    pot_dir = ART_OUT / "Icons" / "Potions"
    if pot_dir.exists():
        for p in pot_dir.glob("potion_v2_*.png"):
            m = re.match(r"potion_v2_([a-z]+)_([0-9A-Fa-f]{6})\.png", p.name)
            if m:
                pairs.add((m.group(1), m.group(2).upper()))

    # 2. Parse GameContentDatabase.cs Color(r, g, b) values
    db_path = ROOT / "Assets" / "Scripts" / "Config" / "GameContentDatabase.cs"
    txt = db_path.read_text(encoding="utf-8")
    for block in txt.split("new PotionRecipeDef"):
        sm = re.search(r'bottleStyle\s*=\s*"([^"]+)"', block)
        cm = re.search(r'liquidColor\s*=\s*new\s+Color\(\s*([0-9.]+)f?\s*,\s*([0-9.]+)f?\s*,\s*([0-9.]+)f?', block)
        if sm and cm:
            r = min(255, max(0, int(round(float(cm.group(1)) * 255))))
            g = min(255, max(0, int(round(float(cm.group(2)) * 255))))
            b = min(255, max(0, int(round(float(cm.group(3)) * 255))))
            pairs.add((sm.group(1), f"{r:02X}{g:02X}{b:02X}"))

    # 3. Special UI bottles from AlchemyTableLayout, FormulaBarLayout, TimingBarLayout
    for style, (r, g, b) in [
        ("round", (0.76, 0.56, 0.96)),  # Mystery potion preview
        ("tall", (0.45, 0.35, 0.58)),   # Experimental brew preview
        ("round", (0.98, 0.32, 0.64)),  # Timing bar flask fallback
    ]:
        pairs.add((style, f"{int(round(r*255)):02X}{int(round(g*255)):02X}{int(round(b*255)):02X}"))

    return sorted(pairs)


# ==============================================================================
# Supersampled 4x AA Cel-Shaded Storybook UI Icons (Exact Art Bible Palette)
# ==============================================================================
def new_hi(size=512):
    return Image.new("RGBA", (size, size), (0, 0, 0, 0))


def finish_hi(img: Image.Image, out_size=128) -> Image.Image:
    return img.resize((out_size, out_size), Image.Resampling.LANCZOS)


def star_poly(cx, cy, r_out, r_in, points=5, rot_deg=-90):
    pts = []
    for i in range(points * 2):
        ang = math.radians(rot_deg + i * 180.0 / points)
        r = r_out if i % 2 == 0 else r_in
        pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
    return pts


def draw_thick_poly(draw, pts, fill, outline=INK_PLUM, width=22):
    draw.polygon(pts, fill=fill)
    n = len(pts)
    for i in range(n):
        p0, p1 = pts[i], pts[(i + 1) % n]
        draw.line([p0, p1], fill=outline, width=width)
        r = width // 2
        draw.ellipse([p0[0] - r, p0[1] - r, p0[0] + r, p0[1] + r], fill=outline)


def render_hud_icons():
    out = ART_OUT / "UI"
    created = []

    def save(name, img, sz=128):
        p = out / f"{name}.png"
        finish_hi(img, sz).save(p, "PNG", optimize=True)
        created.append((name, p))

    # 1. ui_coin (Stacked Shiny Gold Coins matching Ref 1 & 2)
    im = new_hi()
    d = ImageDraw.Draw(im)
    for (cx, cy, rx, ry, h) in [(290, 325, 130, 74, 48), (218, 200, 128, 72, 46)]:
        # Coin side body
        d.ellipse([cx - rx, cy - ry + h, cx + rx, cy + ry + h], fill=GOLD_DEEP, outline=INK_PLUM, width=22)
        d.rectangle([cx - rx, cy, cx + rx, cy + h], fill=GOLD_DEEP)
        d.line([(cx - rx + 11, cy), (cx - rx + 11, cy + h)], fill=INK_PLUM, width=22)
        d.line([(cx + rx - 11, cy), (cx + rx - 11, cy + h)], fill=INK_PLUM, width=22)
        # Coin top face
        d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=GOLD, outline=INK_PLUM, width=22)
        d.ellipse([cx - rx * 0.68, cy - ry * 0.64, cx + rx * 0.68, cy + ry * 0.64], fill=GOLD_LIGHT, outline=GOLD_DEEP, width=10)
        d.ellipse([cx - rx * 0.45, cy - ry * 0.42, cx - rx * 0.12, cy - ry * 0.12], fill=WHITE)
    save("ui_coin", im)

    # 2. ui_star_ribbon (Lavender-Gold Reputation Star Rosette Medal matching Ref 1 & 2)
    im = new_hi()
    d = ImageDraw.Draw(im)
    draw_thick_poly(d, [(255, 290), (355, 455), (295, 435), (262, 472), (200, 325)], LAVENDER, INK_PLUM, 20)
    draw_thick_poly(d, [(295, 285), (420, 412), (370, 410), (352, 456), (250, 325)], VIOLET_DIM, INK_PLUM, 20)
    # Scalloped badge outer circle
    d.ellipse([78, 56, 372, 350], fill=LAVENDER, outline=INK_PLUM, width=24)
    d.ellipse([112, 90, 338, 316], fill=LAVENDER_LIGHT, outline=VIOLET_DIM, width=10)
    draw_thick_poly(d, star_poly(225, 203, 98, 45, 5, -90), GOLD, INK_PLUM, 18)
    d.polygon(star_poly(225, 196, 52, 24, 5, -90), fill=GOLD_LIGHT)
    save("ui_star_ribbon", im)

    # 3. ui_gift (Lilac Ribbon Gift Box matching Ref 1)
    im = new_hi()
    d = ImageDraw.Draw(im)
    # Box base
    d.rounded_rectangle([104, 210, 408, 444], radius=34, fill=LAVENDER, outline=INK_PLUM, width=22)
    d.rectangle([226, 210, 286, 444], fill=GOLD, outline=INK_PLUM, width=16)
    # Lid
    d.rounded_rectangle([78, 146, 434, 232], radius=28, fill=LAVENDER_LIGHT, outline=INK_PLUM, width=22)
    d.rectangle([224, 146, 288, 232], fill=GOLD_LIGHT, outline=INK_PLUM, width=16)
    # Bow loops
    d.ellipse([136, 68, 256, 166], fill=MAGENTA, outline=INK_PLUM, width=20)
    d.ellipse([256, 68, 376, 166], fill=MAGENTA, outline=INK_PLUM, width=20)
    d.ellipse([216, 114, 296, 184], fill=GOLD, outline=INK_PLUM, width=18)
    save("ui_gift", im)

    # 4. ui_day_map (Cream Circular Medallion with Rolled Lavender Scroll Map matching Ref 1 & 2)
    im = new_hi()
    d = ImageDraw.Draw(im)
    d.ellipse([44, 44, 468, 468], fill=CREAM, outline=INK_PLUM, width=24)
    d.ellipse([76, 76, 436, 436], fill=CREAM_SHADE, outline=LAVENDER, width=12)
    # Rolled map parchment
    draw_thick_poly(d, [(142, 168), (370, 146), (344, 344), (118, 366)], LAVENDER_LIGHT, INK_PLUM, 18)
    # Dotted adventure path + X
    for px, py in [(182, 284), (218, 254), (256, 260), (288, 224)]:
        d.ellipse([px - 10, py - 10, px + 10, py + 10], fill=VIOLET_DIM)
    d.line([(294, 190), (336, 232)], fill=CRIMSON, width=16)
    d.line([(336, 190), (294, 232)], fill=CRIMSON, width=16)
    save("ui_day_map", im)

    # 5. ui_close_x (Crimson Wax Round Medallion with Crisp White X matching Ref 1 & 2)
    im = new_hi()
    d = ImageDraw.Draw(im)
    d.ellipse([48, 48, 464, 464], fill=CRIMSON, outline=INK_PLUM, width=26)
    d.arc([84, 84, 428, 428], start=200, end=330, fill=CRIMSON_LIGHT, width=22)
    d.line([(168, 168), (344, 344)], fill=CREAM, width=54)
    d.line([(344, 168), (168, 344)], fill=CREAM, width=54)
    for px, py in [(168, 168), (344, 344), (344, 168), (168, 344)]:
        d.ellipse([px - 27, py - 27, px + 27, py + 27], fill=CREAM)
    save("ui_close_x", im)

    # 6. ui_backpack (Round Cream Medallion with Witch Satchel matching Ref 1 & 2)
    im = new_hi()
    d = ImageDraw.Draw(im)
    d.ellipse([44, 44, 468, 468], fill=CREAM, outline=INK_PLUM, width=24)
    d.ellipse([76, 76, 436, 436], fill=LAVENDER_LIGHT, outline=LAVENDER, width=10)
    # Handle arch
    d.arc([196, 108, 316, 210], start=180, end=360, fill=INK_PLUM, width=24)
    # Satchel body
    d.rounded_rectangle([136, 178, 376, 382], radius=54, fill=VIOLET_DIM, outline=INK_PLUM, width=22)
    # Top flap
    d.rounded_rectangle([132, 164, 380, 272], radius=48, fill=LAVENDER, outline=INK_PLUM, width=22)
    # Gold buckle
    d.rounded_rectangle([224, 240, 288, 304], radius=14, fill=GOLD, outline=INK_PLUM, width=16)
    save("ui_backpack", im)

    # 7. ui_settings (Cozy Antique Brass Cogwheel)
    im = new_hi()
    d = ImageDraw.Draw(im)
    cx, cy = 256, 256
    # 8 gear teeth
    for i in range(8):
        ang = math.radians(i * 45)
        tx = cx + math.cos(ang) * 165
        ty = cy + math.sin(ang) * 165
        d.ellipse([tx - 48, ty - 48, tx + 48, ty + 48], fill=GOLD_DEEP, outline=INK_PLUM, width=22)
    d.ellipse([104, 104, 408, 408], fill=WOOD_LIGHT, outline=INK_PLUM, width=24)
    d.ellipse([142, 142, 370, 370], fill=GOLD, outline=WOOD_DARK, width=12)
    d.ellipse([192, 192, 320, 320], fill=(0, 0, 0, 0), outline=INK_PLUM, width=24)
    save("ui_settings", im)

    # 8. ui_moon_endday (Crisp closed Golden Crescent Moon + Twinkle Stars)
    im = new_hi()
    d = ImageDraw.Draw(im)
    # Build mathematically closed crescent polygon (outer arc + inner arc) for seamless thick dark-plum outline
    crescent_pts = []
    cx1, cy1, r1 = 236.0, 266.0, 162.0
    # Outer arc from -52 deg counter-clockwise to +128 deg (Wait: screen Y down: top-right=-58 deg to bottom-right=+58 deg going via left 180 deg)
    for k in range(41):
        ang = math.radians(52.0 + k * (256.0 / 40.0))
        crescent_pts.append((cx1 + math.cos(ang) * r1, cy1 + math.sin(ang) * r1))
    # Inner concave curve returning from -52 deg back to +52 deg via center-left bulge
    p_top = crescent_pts[-1]
    p_bot = crescent_pts[0]
    for k in range(1, 32):
        t = k / 32.0
        # Quadratic bezier from p_top through (182, 266) to p_bot
        bx, by = 178.0, 266.0
        px = (1 - t) ** 2 * p_top[0] + 2 * (1 - t) * t * bx + t ** 2 * p_bot[0]
        py = (1 - t) ** 2 * p_top[1] + 2 * (1 - t) * t * by + t ** 2 * p_bot[1]
        crescent_pts.append((px, py))
    draw_thick_poly(d, crescent_pts, GOLD, INK_PLUM, 24)
    # Warm top-left crescent gloss highlight
    d.arc([110, 140, 362, 392], start=135, end=235, fill=GOLD_LIGHT, width=22)
    # Sparkle stars
    draw_thick_poly(d, star_poly(366, 166, 52, 18, 4, 0), GOLD_LIGHT, INK_PLUM, 14)
    draw_thick_poly(d, star_poly(388, 272, 34, 12, 4, 0), MAGENTA_LIGHT, INK_PLUM, 12)
    save("ui_moon_endday", im)

    # 9. ui_audio_on & 10. ui_audio_off
    for muted, name in [(False, "ui_audio_on"), (True, "ui_audio_off")]:
        im = new_hi()
        d = ImageDraw.Draw(im)
        fill_col = LAVENDER if not muted else CREAM_SHADE
        draw_thick_poly(d, [(86, 198), (176, 198), (278, 114), (278, 398), (176, 314), (86, 314)], fill_col, INK_PLUM, 22)
        if not muted:
            d.arc([254, 162, 364, 350], start=-52, end=52, fill=INK_PLUM, width=42)
            d.arc([254, 162, 364, 350], start=-52, end=52, fill=GOLD, width=22)
            d.arc([280, 114, 428, 398], start=-55, end=55, fill=INK_PLUM, width=42)
            d.arc([280, 114, 428, 398], start=-55, end=55, fill=MAGENTA, width=22)
        else:
            for w_stroke, col_stroke in [(54, INK_PLUM), (28, CRIMSON)]:
                d.line([(316, 188), (432, 324)], fill=col_stroke, width=w_stroke)
                d.line([(432, 188), (316, 324)], fill=col_stroke, width=w_stroke)
                r = w_stroke // 2
                for px, py in [(316, 188), (432, 324), (432, 188), (316, 324)]:
                    d.ellipse([px - r, py - r, px + r, py + r], fill=col_stroke)
        save(name, im)

    # 11. ui_star_full & 12. ui_star_empty (Rating stars below Formula Bar in Ref 2)
    for filled, name in [(True, "ui_star_full"), (False, "ui_star_empty")]:
        im = new_hi()
        d = ImageDraw.Draw(im)
        pts = star_poly(256, 264, 196, 88, 5, -90)
        draw_thick_poly(d, pts, GOLD if filled else VIOLET_DIM, INK_PLUM, 24)
        if filled:
            d.polygon(star_poly(256, 250, 108, 48, 5, -90), fill=GOLD_LIGHT)
        else:
            d.polygon(star_poly(256, 264, 128, 56, 5, -90), fill=(86, 62, 148, 255))
        save(name, im)

    # 13. ui_nav_contracts (Parchment Scroll + Crimson Wax Seal)
    im = new_hi()
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([118, 92, 394, 420], radius=32, fill=CREAM, outline=INK_PLUM, width=22)
    d.rounded_rectangle([88, 72, 424, 146], radius=36, fill=WOOD_LIGHT, outline=INK_PLUM, width=22)
    d.rounded_rectangle([88, 366, 424, 440], radius=36, fill=WOOD_MID, outline=INK_PLUM, width=22)
    for ly in (194, 246, 298):
        d.line([(168, ly), (336, ly)], fill=INK_MUTED, width=18)
    d.ellipse([278, 266, 386, 374], fill=CRIMSON, outline=INK_PLUM, width=18)
    d.polygon(star_poly(332, 320, 28, 12, 5, -90), fill=GOLD)
    save("ui_nav_contracts", im)

    # 14. ui_nav_market (Cozy Herb & Coin Market Basket)
    im = new_hi()
    d = ImageDraw.Draw(im)
    d.arc([136, 72, 376, 300], start=180, end=360, fill=WOOD_DARK, width=28)
    d.arc([136, 72, 376, 300], start=180, end=360, fill=INK_PLUM, width=10)
    # Goods peeking out
    d.ellipse([142, 162, 246, 266], fill=EMERALD, outline=INK_PLUM, width=18)
    d.ellipse([230, 148, 344, 262], fill=MAGENTA, outline=INK_PLUM, width=18)
    d.ellipse([306, 174, 386, 254], fill=GOLD, outline=INK_PLUM, width=18)
    # Basket body
    draw_thick_poly(d, [(86, 232), (426, 232), (382, 428), (130, 428)], WOOD_MID, INK_PLUM, 22)
    d.rounded_rectangle([68, 206, 444, 268], radius=24, fill=WOOD_LIGHT, outline=INK_PLUM, width=22)
    for lx in (176, 256, 336):
        d.line([(lx, 268), (lx, 420)], fill=WOOD_DARK, width=14)
    save("ui_nav_market", im)

    # 15. ui_nav_garden (Terracotta Pot + Glowing Emerald Magic Sprout)
    im = new_hi()
    d = ImageDraw.Draw(im)
    # Stem & twin leaves
    d.line([(256, 264), (256, 134)], fill=EMERALD_DARK, width=24)
    draw_thick_poly(d, [(256, 184), (146, 102), (128, 178), (212, 226)], EMERALD, INK_PLUM, 20)
    draw_thick_poly(d, [(256, 166), (374, 88), (388, 168), (298, 214)], EMERALD, INK_PLUM, 20)
    draw_thick_poly(d, star_poly(256, 92, 40, 16, 4, 0), GOLD_LIGHT, INK_PLUM, 14)
    # Pot
    draw_thick_poly(d, [(134, 276), (378, 276), (344, 434), (168, 434)], (214, 122, 86, 255), INK_PLUM, 22)
    d.rounded_rectangle([108, 240, 404, 302], radius=22, fill=WOOD_LIGHT, outline=INK_PLUM, width=22)
    save("ui_nav_garden", im)

    # 16. ui_nav_upgrades (Enchanted Peach-Gold Alchemy Sparkle Hammer / Star Emblem)
    im = new_hi()
    d = ImageDraw.Draw(im)
    # Diagonal wooden handle
    draw_thick_poly(d, [(126, 412), (268, 236), (308, 268), (166, 444)], WOOD_MID, INK_PLUM, 20)
    # Hammer head
    draw_thick_poly(d, [(204, 136), (366, 256), (314, 326), (152, 206)], LAVENDER, INK_PLUM, 22)
    draw_thick_poly(d, [(236, 160), (336, 234), (310, 268), (210, 194)], GOLD, INK_PLUM, 14)
    draw_thick_poly(d, star_poly(386, 136, 58, 22, 4, 0), GOLD_LIGHT, INK_PLUM, 16)
    save("ui_nav_upgrades", im)

    # 17-19. Timing Bar Slot Tiles (matching Ref 2: Normal '?', Pink Sparkle, Charred Overheat)
    im = new_hi()
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([32, 32, 480, 480], radius=54, fill=(238, 224, 242, 255), outline=INK_PLUM, width=26)
    d.rounded_rectangle([62, 62, 450, 450], radius=36, fill=(224, 208, 232, 255))
    # Subtle soft question dot mark
    d.arc([182, 118, 330, 258], start=190, end=50, fill=WHITE, width=42)
    d.line([(256, 246), (256, 304)], fill=WHITE, width=42)
    d.ellipse([232, 342, 282, 392], fill=WHITE)
    save("ui_tile_normal", im, 96)

    im = new_hi()
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([32, 32, 480, 480], radius=54, fill=MAGENTA, outline=INK_PLUM, width=26)
    d.rounded_rectangle([60, 60, 452, 452], radius=36, fill=MAGENTA_LIGHT)
    d.rounded_rectangle([60, 180, 452, 452], radius=36, fill=MAGENTA)
    draw_thick_poly(d, star_poly(256, 256, 134, 46, 4, 0), WHITE, MAGENTA, 10)
    draw_thick_poly(d, star_poly(366, 140, 42, 15, 4, 0), GOLD_LIGHT, MAGENTA, 6)
    save("ui_tile_sparkle", im, 96)

    im = new_hi()
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([32, 32, 480, 480], radius=54, fill=(138, 86, 104, 255), outline=INK_PLUM, width=26)
    d.rounded_rectangle([62, 62, 450, 450], radius=36, fill=(112, 66, 84, 255))
    # Jagged crack lines
    d.line([(122, 128), (222, 224), (178, 294), (296, 394)], fill=INK_PLUM, width=26)
    d.line([(368, 122), (274, 212), (336, 286)], fill=INK_PLUM, width=22)
    save("ui_tile_overheat", im, 96)

    return created


def make_contact_sheet(items, out_path: Path, tile_sz=160, cols=6, title=""):
    if not items:
        return
    rows = math.ceil(len(items) / cols)
    pad = 14
    label_h = 22
    w = cols * (tile_sz + pad) + pad
    h = rows * (tile_sz + label_h + pad) + pad
    sheet = Image.new("RGBA", (w, h), (42, 30, 68, 255))
    d = ImageDraw.Draw(sheet)

    for idx, (label, path) in enumerate(items):
        r, c = divmod(idx, cols)
        x0 = pad + c * (tile_sz + pad)
        y0 = pad + r * (tile_sz + label_h + pad)
        # Checkerboard tile behind sprite so any white halo or alpha leak stands out immediately!
        cell = 16
        for yy in range(0, tile_sz, cell):
            for xx in range(0, tile_sz, cell):
                col_c = (68, 54, 104, 255) if ((xx // cell + yy // cell) % 2 == 0) else (92, 76, 134, 255)
                d.rectangle([x0 + xx, y0 + yy, min(x0 + tile_sz, x0 + xx + cell), min(y0 + tile_sz, y0 + yy + cell)], fill=col_c)
        sp = Image.open(path).convert("RGBA")
        sp.thumbnail((tile_sz - 8, tile_sz - 8), Image.Resampling.LANCZOS)
        ox = x0 + (tile_sz - sp.width) // 2
        oy = y0 + (tile_sz - sp.height) // 2
        sheet.paste(sp, (ox, oy), sp)
        d.text((x0 + 2, y0 + tile_sz + 3), label[:22], fill=(255, 245, 220, 255))

    sheet.save(out_path, "PNG")


def main():
    ensure_dirs()

    # 0. Remove obsolete duplicate Baked/ folder (eliminates 50% WebGL PNG duplication!)
    baked_dir = ART_OUT / "Baked"
    if baked_dir.exists():
        shutil.rmtree(baked_dir)
        meta = ART_OUT / "Baked.meta"
        if meta.exists():
            meta.unlink()
        print("Removed obsolete duplicate folder: Assets/Resources/TinyAlchemistArt/Baked")

    # 1. Copy Master Sheets to Assets/Art/MasterSheets/ (outside Resources -> zero build bloat)
    masters = {}
    for name, src in SOURCES.items():
        if not src.exists():
            raise FileNotFoundError(f"Missing master sheet: {src}")
        im = Image.open(src).convert("RGB")
        dst = MASTER_DIR / f"{name}.png"
        im.save(dst, "PNG", optimize=True)
        masters[name] = im
        print(f"Archived master sheet: {dst.relative_to(ROOT)} ({im.size[0]}x{im.size[1]})")

    # 2. Backgrounds (Un-atlased full-bleed backdrops under Resources/TinyAlchemistArt/Backgrounds)
    bg_room = masters["master_bg_atelier_room"].resize((1280, 720), Image.Resampling.LANCZOS)
    p_room = BG_OUT / "bg_atelier_room.png"
    bg_room.save(p_room, "PNG", optimize=True)

    bg_table_rgba = extract_alpha_from_white(
        masters["master_bg_workbench_table"], bg_threshold=236, sat_threshold=22, top_only_flood=True
    ).resize((1280, 720), Image.Resampling.LANCZOS)
    p_table = BG_OUT / "bg_workbench_table.png"
    bg_table_rgba.save(p_table, "PNG", optimize=True)

    qa_props_chars = []
    qa_icons = []
    qa_potions = []
    qa_ui = []

    # 3. Hero Props (master_props_sheet 3x2)
    props_spec = [
        (0, 0, "Props/cauldron_main_v2", 320, True),
        (1, 0, "Props/cat_familiar_v2", 320, False),
        (2, 0, "Props/open_grimoire_v2", 320, False),
        (0, 1, "Props/transmute_pad_v2", 320, False),
        (1, 1, "Props/aging_barrel_v2", 256, False),
        (2, 1, "Props/prop_scroll_chest", 256, False),
    ]
    for col, row, rel, sz, holes in props_spec:
        cell = slice_grid_cell(masters["master_props_sheet"], 3, 2, col, row, margin_frac=0.005)
        rgba = extract_alpha_from_white(cell, interior_holes=holes, hole_min_area=60)
        final = trim_and_fit(rgba, sz, sz, pad_ratio=0.04)
        out_p = ART_OUT / f"{rel}.png"
        final.save(out_p, "PNG", optimize=True)
        qa_props_chars.append((Path(rel).name, out_p))

    # 4. Table Kit (master_table_kit_sheet 3x2)
    kit_spec = [
        (0, 0, "Props/bowl_herbs", 256, False),
        (1, 0, "Props/bowl_curios", 256, False),
        (2, 0, "Props/bowl_crystals", 256, False),
        (0, 1, "UI/crown_badge_v2", 256, False),
        (1, 1, "Props/timing_flask_v2", 256, False),
        (2, 1, "Props/timing_pointer_v2", 128, False),
    ]
    for col, row, rel, sz, holes in kit_spec:
        cell = slice_grid_cell(masters["master_table_kit_sheet"], 3, 2, col, row, margin_frac=0.005)
        rgba = extract_alpha_from_white(cell, interior_holes=holes)
        final = trim_and_fit(rgba, sz, sz, pad_ratio=0.04)
        out_p = ART_OUT / f"{rel}.png"
        final.save(out_p, "PNG", optimize=True)
        qa_props_chars.append((Path(rel).name, out_p))

    # 5. 8 Customer Portraits (2x2 x 2)
    cust_specs = [
        ("master_customers_1", 0, 0, "cust_v2_rabbit"),
        ("master_customers_1", 1, 0, "cust_v2_cat_knight"),
        ("master_customers_1", 0, 1, "cust_v2_baby_dragon"),
        ("master_customers_1", 1, 1, "cust_v2_fox_merchant"),
        ("master_customers_2", 0, 0, "cust_v2_owl_wizard"),
        ("master_customers_2", 1, 0, "cust_v2_bear_chef"),
        ("master_customers_2", 0, 1, "cust_v2_raccoon_thief"),
        ("master_customers_2", 1, 1, "cust_v2_unicorn_envoy"),
    ]
    for sheet_k, col, row, name in cust_specs:
        cell = slice_grid_cell(masters[sheet_k], 2, 2, col, row, margin_frac=0.005)
        rgba = extract_alpha_from_white(cell, interior_holes=False)
        final = trim_and_fit(rgba, 256, 256, pad_ratio=0.03)
        out_p = ART_OUT / "Characters" / f"{name}.png"
        final.save(out_p, "PNG", optimize=True)
        qa_props_chars.append((name, out_p))

    # 6. 12 Ingredients (master_ingredients_sheet 4x3)
    ing_names = [
        ["ing_v2_rose", "ing_v2_moonflower", "ing_v2_mint", "ing_v2_mandrake"],
        ["ing_v2_pouch", "ing_v2_mushroom", "ing_v2_skull", "ing_v2_feather"],
        ["ing_v2_quartz", "ing_v2_ruby", "ing_v2_emerald", "ing_v2_opal"],
    ]
    for row in range(3):
        for col in range(4):
            name = ing_names[row][col]
            cell = slice_grid_cell(masters["master_ingredients_sheet"], 4, 3, col, row, margin_frac=0.005)
            rgba = extract_alpha_from_white(cell, interior_holes=False)
            final = trim_and_fit(rgba, 128, 128, pad_ratio=0.05)
            out_p = ART_OUT / "Icons" / "Ingredients" / f"{name}.png"
            final.save(out_p, "PNG", optimize=True)
            qa_icons.append((name, out_p))

    # 7. 5 Weathers + 5 Relics + 4 Toys + 2 Hearts (master_extras_sheet 4x4)
    extras_spec = [
        (0, 0, "Icons/Weathers/weather_v2_weather_sunny_solstice", False),
        (1, 0, "Icons/Weathers/weather_v2_weather_moonlit_eclipse", False),
        (2, 0, "Icons/Weathers/weather_v2_weather_starfall_shower", False),
        (3, 0, "Icons/Weathers/weather_v2_weather_abyssal_fog", False),
        (0, 1, "Icons/Weathers/weather_v2_weather_golden_dew", False),
        (1, 1, "Icons/Relics/relic_v1_relic_golden_carrot", False),
        (2, 1, "Icons/Relics/relic_v1_relic_knight_brooch", False),
        (3, 1, "Icons/Relics/relic_v1_relic_dragon_scale", False),
        (0, 2, "Icons/Relics/relic_v1_relic_gilded_abacus", True),
        (1, 2, "Icons/Relics/relic_v1_relic_celestial_astrolabe", True),
        (2, 2, "Icons/Toys/toy_v1_toy_bell_collar", True),
        (3, 2, "Icons/Toys/toy_v1_toy_star_mouse", False),
        (0, 3, "Icons/Toys/toy_v1_toy_velvet_cushion", False),
        (1, 3, "Icons/Toys/toy_v1_toy_archmage_tiara", False),
        (2, 3, "UI/heart_v1_full", False),
        (3, 3, "UI/heart_v1_empty", False),
    ]
    for col, row, rel, holes in extras_spec:
        cell = slice_grid_cell(masters["master_extras_sheet"], 4, 4, col, row, margin_frac=0.005)
        rgba = extract_alpha_from_white(cell, interior_holes=holes, hole_min_area=35)
        final = trim_and_fit(rgba, 128, 128, pad_ratio=0.05)
        out_p = ART_OUT / f"{rel}.png"
        final.save(out_p, "PNG", optimize=True)
        qa_icons.append((Path(rel).name, out_p))

    # 8. 6 Master Potion Archetypes -> ALL 33+ Recipe & UI Potion Bottles
    base_bottles = {}
    bottle_grid = [
        (0, 0, "striped", False),
        (1, 0, "round", False),
        (2, 0, "tall", False),
        (0, 1, "heart", False),
        (1, 1, "crystal", False),
        (2, 1, "royal", True),  # punch hollow handle loops cleanly!
    ]
    for col, row, style, holes in bottle_grid:
        cell = slice_grid_cell(masters["master_potions_sheet"], 3, 2, col, row, margin_frac=0.005)
        rgba = extract_alpha_from_white(cell, interior_holes=holes, hole_min_area=50)
        hi = trim_and_fit(rgba, 256, 256, pad_ratio=0.04)
        base_bottles[style] = hi
        base_p = ART_OUT / "Icons" / "Potions" / f"potion_base_{style}.png"
        hi.resize((128, 128), Image.Resampling.LANCZOS).save(base_p, "PNG", optimize=True)

    potion_keys = collect_all_potion_keys()
    for style, hex_col in potion_keys:
        base_img = base_bottles.get(style, base_bottles["round"])
        tinted = recolor_potion_liquid(base_img, hex_col).resize((128, 128), Image.Resampling.LANCZOS)
        out_p = ART_OUT / "Icons" / "Potions" / f"potion_v2_{style}_{hex_col}.png"
        tinted.save(out_p, "PNG", optimize=True)
        qa_potions.append((f"{style}_{hex_col}", out_p))

    # 9. 4 Ornate 9-Slice Storybook UI Frames (master_ui_frames_sheet 2x2)
    frames_spec = [
        (0, 0, "frame_modal_ornate", 384, 340),
        (1, 0, "frame_parchment_card", 320, 232),
        (0, 1, "frame_formula_banner", 440, 116),
        (1, 1, "frame_timing_bar", 480, 136),
    ]
    for col, row, name, tw, th in frames_spec:
        cell = slice_grid_cell(masters["master_ui_frames_sheet"], 2, 2, col, row, margin_frac=0.005)
        rgba = extract_alpha_from_white(cell, interior_holes=False)
        final = trim_and_fit(rgba, tw, th, pad_ratio=0.02, preserve_aspect=True)
        out_p = ART_OUT / "UI" / "Frames" / f"{name}.png"
        final.save(out_p, "PNG", optimize=True)
        qa_ui.append((name, out_p))

    # 10. Supersampled 4x AA Cel-Shaded HUD & Nav UI Icons
    qa_ui.extend(render_hud_icons())

    # 11. Bundle Vietnamese-complete Roboto-Bold.ttf
    roboto_src = ROOT / "Library" / "PackageCache" / "com.unity.searcher@a463122f2c00" / "Editor" / "Resources" / "FlatSkin" / "Font" / "Roboto-Bold.ttf"
    roboto_dst = FONT_OUT / "Roboto-Bold.ttf"
    if roboto_src.exists():
        shutil.copy2(roboto_src, roboto_dst)
        print(f"Bundled Vietnamese-complete font: {roboto_dst.relative_to(ROOT)} ({roboto_dst.stat().st_size} bytes)")

    # 12. Build Checkerboard QA Contact Sheets + Backdrop Layer Composite Preview
    make_contact_sheet(qa_props_chars, SCRATCH_DIR / "qa_contact_props_chars.png", tile_sz=176, cols=5)
    make_contact_sheet(qa_icons, SCRATCH_DIR / "qa_contact_icons.png", tile_sz=140, cols=7)
    make_contact_sheet(qa_potions, SCRATCH_DIR / "qa_contact_potions.png", tile_sz=132, cols=7)
    make_contact_sheet(qa_ui, SCRATCH_DIR / "qa_contact_ui.png", tile_sz=150, cols=6)

    # Composite Room + Workbench Tablecloth preview to verify clean layering!
    comp = bg_room.convert("RGBA").copy()
    comp.alpha_composite(bg_table_rgba)
    comp.save(SCRATCH_DIR / "qa_backdrop_composite.png", "PNG")

    # Report total runtime Resources/TinyAlchemistArt disk footprint
    total_bytes = sum(p.stat().st_size for p in ART_OUT.rglob("*.png"))
    total_files = sum(1 for _ in ART_OUT.rglob("*.png"))
    print(f"DONE! Exported {total_files} canonical PNG sprites ({total_bytes / (1024*1024):.2f} MB total under Resources/TinyAlchemistArt).")


if __name__ == "__main__":
    main()
