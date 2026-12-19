"""Draw the combat HUD's sprites and write its mockup, from one set of shapes.

    python tools/art/hud_art.py             # every sprite, into magus-unity/Assets/Magus/Art/UI
    python tools/art/hud_art.py --mockup    # Docs/Mockups/hud.html (the same shapes, laid out at 1920x1080)
    python tools/art/hud_art.py frame_offense_line icon_fireball   # only these sprites

A headless Edge or Chrome draws the SVG on a transparent page, which is cut into PNGs. Sprites are
2 pixels per mockup pixel: `Magus > UI > Build Combat HUD` imports them at 200 pixels per unit, so
one mockup pixel is one canvas unit at the 1920x1080 reference. White sprites are tinted in Unity.
Rerunning overwrites the PNGs. Needs Pillow.
"""
import argparse
import math
import os
import subprocess
import tempfile
import time

from PIL import Image

SCALE = 2
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BROWSERS = [
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
]

# ---- Palette (Docs/Mockups/hud.html; the Unity side is UiTheme.cs) ----
INK = "#151A2E"         # panels, outlines
INK_SOFT = "#262C48"
CREAM = "#FFF3DA"       # text, borders
GOLD = "#FFC94A"        # Resonance, Perfect
HP = "#F0485E"
ELEMENT = {"fire": "#FF7A2E", "water": "#3AA8FF", "wind": "#5EE6A0", "earth": "#D69A52"}
MOTE = "#C9B8FF"

# ---- Shapes, in a 112 x 112 box (the prepared slot) ----
# Kinds are shapes (SPEC.md): Offense is a blade-tipped badge, Defense a shield, Support a round seal.
FRAME = {
    "offense": "M56 5 L107 38 L107 107 L5 107 L5 38 Z",
    "defense": "M6 7 H106 V54 C106 82 84 99 56 108 C28 99 6 82 6 54 Z",
    "support": "M56 4 A52 52 0 1 1 55.99 4 Z",
}

# Glyphs in a 64 x 64 box: the kind and intent shapes (sword, shield, spiral).
SWORD = "M32 4 L39 12 L39 40 L48 40 L48 46 L36 46 L36 54 L41 60 L23 60 L28 54 L28 46 L16 46 L16 40 L25 40 L25 12 Z"
SHIELD = "M10 8 H54 V30 C54 46 44 55 32 60 C20 55 10 46 10 30 Z"


def spiral_path(cx=32, cy=32, turns=2.4, r0=2.5, r1=25, steps=90):
    pts = []
    for i in range(steps + 1):
        t = i / steps
        a = t * turns * 2 * math.pi
        r = r0 + (r1 - r0) * t
        pts.append(f"{cx + r * math.cos(a):.2f} {cy + r * math.sin(a):.2f}")
    return "M" + " L".join(pts)


SPIRAL = spiral_path()

GLYPH = {
    "sword": f'<path d="{SWORD}" fill="#fff" stroke="{INK}" stroke-width="4" stroke-linejoin="round" paint-order="stroke"/>',
    "shield": f'<path d="{SHIELD}" fill="#fff" stroke="{INK}" stroke-width="4" stroke-linejoin="round" paint-order="stroke"/>'
              f'<path d="M32 14 V52" stroke="{INK}" stroke-width="3" opacity=".35"/>',
    "spiral": f'<path d="{SPIRAL}" fill="none" stroke="{INK}" stroke-width="12" stroke-linecap="round"/>'
              f'<path d="{SPIRAL}" fill="none" stroke="#fff" stroke-width="6" stroke-linecap="round"/>',
}


def star_points(cx, cy, outer, inner, points, rot=-90):
    out = []
    for i in range(points * 2):
        r = outer if i % 2 == 0 else inner
        a = math.radians(rot + 180 * i / points)
        out.append(f"{cx + r * math.cos(a):.2f},{cy + r * math.sin(a):.2f}")
    return " ".join(out)


# Spell icons: full color, in a 80 x 80 box, drawn over the slot's dark fill.
ICON = {
    "icon_fireball": f'''
        <defs><radialGradient id="fb" cx=".42" cy=".42" r=".6"><stop offset="0" stop-color="#FFF6B0"/><stop offset=".45" stop-color="#FFB13B"/><stop offset="1" stop-color="#E8461E"/></radialGradient></defs>
        <path d="M18 62 C6 46 14 26 30 20 C28 30 36 32 38 24 C44 12 58 8 70 6 C62 16 66 24 74 26 C70 34 74 44 70 54 C64 70 34 78 18 62 Z" fill="#E8461E" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>
        <circle cx="38" cy="50" r="20" fill="url(#fb)" stroke="{INK}" stroke-width="4"/>
        <circle cx="31" cy="43" r="6" fill="#FFFBE0" opacity=".9"/>''',
    "icon_waterjet": f'''
        <path d="M8 50 C24 30 44 26 72 22 L72 34 C50 36 34 42 20 60 Z" fill="#3AA8FF" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>
        <path d="M8 66 C26 52 46 48 72 46 L72 56 C52 58 36 62 22 74 Z" fill="#7CC8FF" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>
        <circle cx="64" cy="14" r="5" fill="#BFE6FF" stroke="{INK}" stroke-width="3"/>
        <circle cx="74" cy="64" r="4" fill="#BFE6FF" stroke="{INK}" stroke-width="3"/>''',
    "icon_bubble": f'''
        <defs><radialGradient id="bb" cx=".38" cy=".35" r=".7"><stop offset="0" stop-color="#E6F6FF"/><stop offset=".55" stop-color="#6CC2FF"/><stop offset="1" stop-color="#2E7FD6"/></radialGradient></defs>
        <circle cx="40" cy="42" r="30" fill="url(#bb)" stroke="{INK}" stroke-width="4"/>
        <path d="M22 34 A20 20 0 0 1 36 20" fill="none" stroke="#fff" stroke-width="6" stroke-linecap="round"/>
        <circle cx="56" cy="58" r="4" fill="#fff" opacity=".8"/>''',
    "icon_mote": f'''
        <polygon points="{star_points(40, 40, 30, 12, 4)}" fill="{MOTE}" stroke="{INK}" stroke-width="4" stroke-linejoin="round"/>
        <circle cx="40" cy="40" r="8" fill="#fff"/>''',
    "icon_dodge": f'''
        <path d="M10 56 C22 56 30 44 40 32 C48 22 58 16 72 16" fill="none" stroke="{INK}" stroke-width="12" stroke-linecap="round"/>
        <path d="M10 56 C22 56 30 44 40 32 C48 22 58 16 72 16" fill="none" stroke="#fff" stroke-width="6" stroke-linecap="round"/>
        <path d="M6 40 H24 M10 70 H30" stroke="#fff" stroke-width="5" stroke-linecap="round" opacity=".7"/>
        <path d="M62 6 L76 16 L62 28" fill="none" stroke="{INK}" stroke-width="10" stroke-linecap="round" stroke-linejoin="round"/>
        <path d="M62 6 L76 16 L62 28" fill="none" stroke="#fff" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"/>''',
}

# Status icons: 40 x 40, full color with a dark disc behind.
STATUS = {
    "status_burning": f'<path d="M20 4 C24 12 32 16 32 26 C32 34 26 38 20 38 C14 38 8 34 8 26 C8 20 12 16 14 12 C16 18 18 18 20 16 C20 12 18 8 20 4 Z" fill="{ELEMENT["fire"]}" stroke="{INK}" stroke-width="3" stroke-linejoin="round"/><path d="M20 22 C24 26 25 30 22 34 C18 35 15 32 17 28 Z" fill="#FFE27A"/>',
    "status_wet": f'<path d="M20 3 C26 14 32 20 32 27 A12 12 0 0 1 8 27 C8 20 14 14 20 3 Z" fill="{ELEMENT["water"]}" stroke="{INK}" stroke-width="3" stroke-linejoin="round"/><path d="M14 27 A6 6 0 0 0 19 33" fill="none" stroke="#fff" stroke-width="3" stroke-linecap="round"/>',
    "status_rooted": f'<path d="M20 36 V18 M20 24 C12 22 8 16 8 8 C16 10 20 14 20 20 M20 22 C26 18 32 18 34 10 C26 10 22 14 20 18" fill="{ELEMENT["earth"]}" stroke="{INK}" stroke-width="3" stroke-linejoin="round" stroke-linecap="round"/><path d="M10 36 H30" stroke="{INK}" stroke-width="3" stroke-linecap="round"/>',
    "status_swept": f'<path d="M4 14 H24 A6 6 0 1 0 18 8 M4 22 H32 A6 6 0 1 1 26 28 M8 30 H18" fill="none" stroke="{INK}" stroke-width="8" stroke-linecap="round"/><path d="M4 14 H24 A6 6 0 1 0 18 8 M4 22 H32 A6 6 0 1 1 26 28 M8 30 H18" fill="none" stroke="{ELEMENT["wind"]}" stroke-width="4" stroke-linecap="round"/>',
}


def sprites():
    """name -> (width, height, svg body), in mockup pixels."""
    s = {}
    for kind, d in FRAME.items():
        # The slot: dark fill (tinted in Unity), a thick outline (tinted the element), a soft glow (Empowered).
        s[f"frame_{kind}_fill"] = (112, 112, f'<path d="{d}" fill="#fff"/>')
        s[f"frame_{kind}_line"] = (112, 112, f'<path d="{d}" fill="none" stroke="{INK}" stroke-width="10" stroke-linejoin="round"/>'
                                             f'<path d="{d}" fill="none" stroke="#fff" stroke-width="5" stroke-linejoin="round"/>')
        s[f"frame_{kind}_glow"] = (160, 160, f'<g transform="translate(24 24)" style="filter:blur(9px)"><path d="{d}" fill="none" stroke="#fff" stroke-width="16"/></g>')
    for name, body in GLYPH.items():
        s[f"glyph_{name}"] = (64, 64, body)
    for name, body in ICON.items():
        s[name] = (80, 80, body)
    for name, body in STATUS.items():
        s[name] = (40, 40, body)

    # Resonance pips (full color) and Poise pips (white, tinted).
    gem = "M14 2 L26 14 L14 26 L2 14 Z"
    s["pip_resonance_empty"] = (28, 28, f'<path d="{gem}" fill="{INK_SOFT}" stroke="{CREAM}" stroke-width="2.5" stroke-linejoin="round" opacity=".9"/>')
    s["pip_resonance_full"] = (28, 28, f'<path d="{gem}" fill="{GOLD}" stroke="{INK}" stroke-width="2.5" stroke-linejoin="round"/><path d="M14 6 L20 12 L14 12 Z" fill="#fff" opacity=".85"/>')
    s["pip_poise"] = (16, 16, '<path d="M8 1 L15 8 L8 15 L1 8 Z" fill="#fff" stroke="#151A2E" stroke-width="2"/>')

    # Rounded boxes, drawn small and 9-sliced in Unity (borders in UiArt.cs).
    s["panel"] = (48, 48, f'<rect x="2" y="2" width="44" height="44" rx="14" fill="{INK}" fill-opacity=".86" stroke="{CREAM}" stroke-opacity=".55" stroke-width="2.5"/>')
    s["bar_frame"] = (40, 32, f'<rect x="1.5" y="1.5" width="37" height="29" rx="10" fill="{INK}" stroke="{CREAM}" stroke-width="3"/>')
    s["bar_fill"] = (24, 22, '<rect x="0" y="0" width="24" height="22" rx="7" fill="#fff"/><rect x="3" y="3" width="18" height="6" rx="3" fill="#fff" opacity=".0"/>')
    s["bar_shine"] = (24, 22, '<rect x="3" y="3" width="18" height="6" rx="3" fill="#fff" opacity=".35"/>')
    s["keycap"] = (34, 34, f'<rect x="2" y="2" width="30" height="30" rx="8" fill="{CREAM}" stroke="{INK}" stroke-width="3"/><rect x="5" y="22" width="24" height="6" rx="3" fill="{INK}" opacity=".12"/>')

    # The windup ring (white, a radial fill in Unity) and its track.
    s["ring"] = (96, 96, '<circle cx="48" cy="48" r="40" fill="none" stroke="#fff" stroke-width="9"/>')
    s["ring_track"] = (96, 96, f'<circle cx="48" cy="48" r="40" fill="none" stroke="{INK}" stroke-width="14" opacity=".8"/><circle cx="48" cy="48" r="36" fill="{INK}" opacity=".9"/>')
    s["aether"] = (40, 40, f'<path d="M20 2 L33 14 L20 38 L7 14 Z" fill="#9CF4FF" stroke="{INK}" stroke-width="3" stroke-linejoin="round"/><path d="M7 14 H33 M20 2 L16 14 L20 38 L24 14 Z" fill="none" stroke="{INK}" stroke-width="2" opacity=".5"/>')
    s["glow_soft"] = (128, 128, '<defs><radialGradient id="g"><stop offset="0" stop-color="#fff" stop-opacity=".9"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient></defs><circle cx="64" cy="64" r="64" fill="url(#g)"/>')

    # World textures (ground decals), white, tinted by material: the target ring and the telegraph.
    ticks = "".join(
        f'<path d="M{128 + 102 * math.cos(math.radians(a)):.1f} {128 + 102 * math.sin(math.radians(a)):.1f} L{128 + 118 * math.cos(math.radians(a)):.1f} {128 + 118 * math.sin(math.radians(a)):.1f}" stroke="#fff" stroke-width="10" stroke-linecap="round"/>'
        for a in (0, 90, 180, 270))
    s["world_target_ring"] = (256, 256, f'<circle cx="128" cy="128" r="94" fill="none" stroke="#fff" stroke-width="10"/>{ticks}')
    s["world_telegraph"] = (256, 256, '<defs><radialGradient id="t"><stop offset=".55" stop-color="#fff" stop-opacity=".12"/><stop offset=".93" stop-color="#fff" stop-opacity=".45"/><stop offset=".95" stop-color="#fff" stop-opacity="1"/><stop offset="1" stop-color="#fff" stop-opacity="1"/></radialGradient></defs><circle cx="128" cy="128" r="126" fill="url(#t)"/>')
    return s


# ------------------------------------------------------------------------------------------------
# Mockup
# ------------------------------------------------------------------------------------------------

def inline(name, w=None, h=None, style=""):
    sw, sh, body = sprites()[name]
    return f'<svg width="{w or sw}" height="{h or sh}" viewBox="0 0 {sw} {sh}" style="{style}">{body}</svg>'


def slot_html(kind, element, icon, key, name, cooldown=None, empowered=False, size=112):
    color = ELEMENT.get(element, MOTE)
    d = FRAME[kind]
    glow = (f'<svg width="{size*160/112:.0f}" height="{size*160/112:.0f}" viewBox="0 0 160 160" style="position:absolute;left:{-size*24/112:.0f}px;top:{-size*24/112:.0f}px">'
            f'<g transform="translate(24 24)" style="filter:blur(9px)"><path d="{d}" fill="none" stroke="{GOLD}" stroke-width="16"/></g></svg>') if empowered else ""
    sweep = ""
    if cooldown:
        frac, secs = cooldown
        a = 2 * math.pi * frac
        x, y = 56 + 80 * math.sin(a), 56 - 80 * math.cos(a)
        large = 1 if frac > 0.5 else 0
        sweep = (f'<clipPath id="c{key}"><path d="{d}"/></clipPath>'
                 f'<path clip-path="url(#c{key})" d="M56 56 L56 -24 A80 80 0 {large} 1 {x:.1f} {y:.1f} Z" fill="#000" opacity=".62"/>')
        label = f'<div class="cd" style="font-size:{size*0.30:.0f}px">{secs}</div>'
    else:
        label = ""
    return f'''<div class="slot" style="width:{size}px;height:{size}px">{glow}
      <svg width="{size}" height="{size}" viewBox="0 0 112 112" style="position:absolute;left:0;top:0">
        <path d="{d}" fill="{INK_SOFT}"/>
        <g transform="translate(16 18)">{ICON[icon]}</g>
        {sweep}
        <path d="{d}" fill="none" stroke="{INK}" stroke-width="10" stroke-linejoin="round"/>
        <path d="{d}" fill="none" stroke="{color}" stroke-width="5" stroke-linejoin="round"/>
      </svg>{label}
      {f'<div class="key">{key}</div>' if key else ''}
      {f'<div class="sname">{name}</div>' if name else ''}
    </div>'''


def enemy_marker(x, y, glyph, element, progress, name, hp, statuses=(), poise=None, target=False):
    color = ELEMENT[element]
    a = 2 * math.pi * progress
    ex, ey = 48 + 42 * math.sin(a), 48 - 42 * math.cos(a)
    arc = f'<path d="M48 6 A42 42 0 {1 if progress > .5 else 0} 1 {ex:.1f} {ey:.1f}" fill="none" stroke="{color}" stroke-width="9" stroke-linecap="round"/>' if glyph else ""
    icon = (f'<svg width="96" height="96" viewBox="0 0 96 96"><circle cx="48" cy="48" r="42" fill="none" stroke="{INK}" stroke-width="15" opacity=".8"/>'
            f'<circle cx="48" cy="48" r="36" fill="{INK}" opacity=".9"/>{arc}'
            f'<g transform="translate(16 16)" style="color:{color}"><g fill="{color}">{GLYPH[glyph].replace("#fff", color)}</g></g></svg>'
            f'<div class="iname">{name}</div>') if glyph else ""
    st = "".join(inline(s, 24, 24) for s in statuses)
    po = "".join(inline("pip_poise", 14, 14, f"filter:drop-shadow(0 0 0 {GOLD})") for _ in range(poise or 0))
    return f'''<div class="marker" style="left:{x}px;top:{y}px">{icon}
      <div class="mrow">{st}{po}</div>
      <div class="mbar"><div style="width:{hp}%"></div></div></div>'''


def mockup_html():
    pips = inline("pip_resonance_full") * 2 + inline("pip_resonance_empty")
    scene = f'''
    <svg class="scene" viewBox="0 0 1920 1080" preserveAspectRatio="xMidYMid slice">
      <defs>
        <radialGradient id="sky" cx=".5" cy="0" r="1"><stop offset="0" stop-color="#BFE3F2"/><stop offset="1" stop-color="#8FC7E0"/></radialGradient>
        <radialGradient id="grass" cx=".5" cy=".55" r=".65"><stop offset="0" stop-color="#9AD46A"/><stop offset=".7" stop-color="#77B955"/><stop offset="1" stop-color="#4F8F45"/></radialGradient>
        <radialGradient id="stone" cx=".5" cy=".5" r=".5"><stop offset="0" stop-color="#E6D6B4"/><stop offset="1" stop-color="#C9B48E"/></radialGradient>
      </defs>
      <rect width="1920" height="1080" fill="url(#sky)"/>
      <path d="M0 260 C300 200 520 240 760 210 C1040 170 1300 230 1520 200 C1700 180 1820 210 1920 200 V1080 H0 Z" fill="#5E9C58"/>
      <ellipse cx="960" cy="640" rx="980" ry="470" fill="url(#grass)" stroke="#2E4A35" stroke-width="6"/>
      <ellipse cx="960" cy="640" rx="430" ry="230" fill="url(#stone)" stroke="#8A7556" stroke-width="5"/>
      <g stroke="#8A7556" stroke-width="3" fill="none" opacity=".6">
        <ellipse cx="960" cy="640" rx="300" ry="160"/><ellipse cx="960" cy="640" rx="160" ry="86"/>
        <path d="M960 410 V870 M530 640 H1390 M660 475 L1260 805 M660 805 L1260 475"/></g>
      {"".join(f'<g transform="translate({x} {y}) scale({s})"><path d="M-60 0 C-70 -50 -30 -90 0 -96 C40 -90 70 -50 60 0 Z" fill="#8C93A8" stroke="#2A2F45" stroke-width="6"/><path d="M-30 -70 C-10 -84 20 -84 34 -64" stroke="#C2C8DA" stroke-width="10" fill="none" stroke-linecap="round"/></g>' for x, y, s in [(170, 360, 1.3), (330, 300, .9), (1600, 330, 1.2), (1780, 420, 1.5), (90, 600, 1.6), (1850, 700, 1.4)])}
      {"".join(f'<g transform="translate({x} {y}) scale({s})"><rect x="-10" y="-30" width="20" height="40" fill="#7A5236" stroke="#2A2F45" stroke-width="5"/><path d="M0 -190 L70 -30 H-70 Z" fill="#3F8F5A" stroke="#1F3A30" stroke-width="6" stroke-linejoin="round"/><path d="M0 -190 L30 -110 L-10 -100 Z" fill="#6CC27C"/></g>' for x, y, s in [(250, 300, 1.0), (440, 250, .8), (1480, 260, .9), (1690, 300, 1.1), (60, 420, 1.2)])}
      <g transform="translate(1240 470)"><path d="M0 -150 L30 -40 L0 0 L-30 -40 Z" fill="#9CF4FF" stroke="#1F3A55" stroke-width="6" stroke-linejoin="round"/><ellipse cx="0" cy="4" rx="40" ry="12" fill="#000" opacity=".2"/></g>
      <!-- telegraph under the Sentinel, target ring under the slime -->
      <ellipse cx="1280" cy="700" rx="190" ry="100" fill="{ELEMENT["earth"]}" fill-opacity=".18" stroke="{ELEMENT["earth"]}" stroke-width="6"/>
      <ellipse cx="760" cy="560" rx="62" ry="30" fill="none" stroke="#fff" stroke-width="5"/>
      <!-- units -->
      <g transform="translate(960 720)"><ellipse rx="34" ry="12" fill="#000" opacity=".25"/><path d="M-26 0 C-30 -60 -20 -100 0 -104 C20 -100 30 -60 26 0 Z" fill="#E4503E" stroke="{INK}" stroke-width="6"/><circle cy="-120" r="24" fill="#FFE1C8" stroke="{INK}" stroke-width="6"/><path d="M-26 -126 C-20 -156 20 -156 26 -126 Z" fill="#B8323A" stroke="{INK}" stroke-width="6"/></g>
      {"".join(f'<g transform="translate({x} {y})"><ellipse rx="44" ry="14" fill="#000" opacity=".25"/><path d="M-42 0 C-46 -40 -20 -64 0 -64 C20 -64 46 -40 42 0 Z" fill="{c}" stroke="{INK}" stroke-width="6"/><circle cx="-12" cy="-30" r="6" fill="{INK}"/><circle cx="12" cy="-30" r="6" fill="{INK}"/></g>' for x, y, c in [(760, 560, "#FF8A3A"), (640, 640, "#FF8A3A"), (1110, 470, "#5AB2FF")])}
      <g transform="translate(1280 700)"><ellipse rx="70" ry="20" fill="#000" opacity=".25"/><path d="M-62 0 L-54 -110 L0 -136 L54 -110 L62 0 Z" fill="#B58A5A" stroke="{INK}" stroke-width="7" stroke-linejoin="round"/><rect x="-26" y="-96" width="52" height="16" rx="6" fill="{INK}"/></g>
    </svg>'''

    return f'''<!doctype html><html><head><meta charset="utf-8"><title>Magus — combat HUD mockup</title>
<style>
  @font-face {{ font-family: Komika; src: url("../../magus-unity/Assets/Magus/Fonts/KOMIKAX_.ttf"); }}
  @font-face {{ font-family: Liberation; src: url("../../magus-unity/Assets/TextMesh Pro/Fonts/LiberationSans.ttf"); }}
  body {{ margin:0; background:#0c0f1c; color:{CREAM}; font-family: Liberation, Arial, sans-serif; }}
  .wrap {{ width:1920px; height:1080px; position:relative; overflow:hidden; transform-origin:0 0; }}
  .scene {{ position:absolute; inset:0; width:1920px; height:1080px; }}
  .d {{ font-family: Komika, "Arial Black", sans-serif; }}
  .out {{ text-shadow: -3px -3px 0 {INK}, 3px -3px 0 {INK}, -3px 3px 0 {INK}, 3px 3px 0 {INK}, 0 4px 0 {INK}; }}
  .out2 {{ text-shadow: -2px -2px 0 {INK}, 2px -2px 0 {INK}, -2px 2px 0 {INK}, 2px 2px 0 {INK}; }}
  .panel {{ position:absolute; background:rgba(21,26,46,.86); border:2.5px solid rgba(255,243,218,.55); border-radius:14px; }}
  .slot {{ position:relative; }}
  .slot .key {{ position:absolute; left:-8px; top:-8px; width:34px; height:34px; border-radius:8px; background:{CREAM}; border:3px solid {INK}; box-sizing:border-box;
               color:{INK}; font:20px Komika; display:flex; align-items:center; justify-content:center; }}
  .slot .cd {{ position:absolute; inset:0; display:flex; align-items:center; justify-content:center; font-family:Komika; color:#fff; }}
  .slot .cd {{ text-shadow: -2px -2px 0 {INK}, 2px -2px 0 {INK}, -2px 2px 0 {INK}, 2px 2px 0 {INK}; }}
  .slot .sname {{ position:absolute; top:calc(100% + 8px); left:-30px; right:-30px; text-align:center; font-size:16px; font-weight:bold; }}
  .slot .sname {{ text-shadow: -2px -2px 0 {INK}, 2px -2px 0 {INK}, -2px 2px 0 {INK}, 2px 2px 0 {INK}; }}
  .marker {{ position:absolute; transform:translate(-50%,-100%); display:flex; flex-direction:column; align-items:center; gap:4px; }}
  .marker .iname {{ font:bold 16px Liberation; margin-top:-6px; }}
  .marker .iname {{ text-shadow: -2px -2px 0 {INK}, 2px -2px 0 {INK}, -2px 2px 0 {INK}, 2px 2px 0 {INK}; }}
  .marker .mrow {{ display:flex; gap:3px; align-items:center; min-height:4px; }}
  .marker .mbar {{ width:90px; height:12px; border-radius:6px; background:{INK}; border:2px solid {CREAM}; box-sizing:border-box; overflow:hidden; }}
  .marker .mbar div {{ height:100%; background:{HP}; }}
  .notes {{ width:1920px; padding:32px 48px; box-sizing:border-box; font-size:17px; line-height:1.5; color:#d8d2c2; }}
  .notes h2 {{ font-family:Komika; color:{GOLD}; font-weight:normal; }}
  .notes table {{ border-collapse:collapse; }} .notes td, .notes th {{ border:1px solid #3a4060; padding:6px 12px; text-align:left; }}
</style></head><body>
<div class="wrap" id="hud">
  {scene}
  <!-- enemy markers (screen space, over each enemy's head) -->
  {enemy_marker(760, 486, "sword", "fire", .7, "Lunge", 60, ["status_wet"], target=True)}
  {enemy_marker(640, 566, None, "fire", 0, "", 100)}
  {enemy_marker(1110, 396, "spiral", "water", .35, "Mend", 80, ["status_burning"])}
  {enemy_marker(1280, 552, "sword", "earth", .5, "Slam", 72, [], poise=2)}
  <!-- words -->
  <div class="d out" style="position:absolute;left:1110px;top:300px;transform:translate(-50%,0) rotate(-4deg);font-size:52px;color:{GOLD}">PERFECT</div>

  <!-- top left: room -->
  <div class="panel" style="left:32px;top:28px;width:260px;height:84px">
    <div class="d out2" style="position:absolute;left:20px;top:10px;font-size:28px">ROOM 3 / 7</div>
    <div class="out2" style="position:absolute;left:21px;top:50px;font-size:18px;font-weight:bold;opacity:.85">Ashfen</div>
  </div>
  <!-- top right: Aether -->
  <div class="panel" style="right:32px;top:28px;width:150px;height:60px">
    {inline("aether", 36, 36, "position:absolute;left:16px;top:10px")}
    <div class="d out2" style="position:absolute;left:62px;top:12px;font-size:28px">142</div>
  </div>
  <!-- bottom left: HP -->
  <div style="position:absolute;left:40px;bottom:44px;width:440px;height:62px">
    <div class="d out2" style="position:absolute;left:2px;top:0;font-size:20px">HP</div>
    <div style="position:absolute;left:0;top:28px;width:440px;height:34px;border-radius:10px;background:{INK};border:3px solid {CREAM};box-sizing:border-box;overflow:hidden">
      <div style="position:absolute;left:3px;top:3px;bottom:3px;width:76%;border-radius:7px;background:{HP}"></div>
      <div style="position:absolute;left:6px;top:5px;height:6px;width:74%;border-radius:3px;background:#fff;opacity:.35"></div>
    </div>
    <div class="d out2" style="position:absolute;right:12px;top:31px;font-size:22px">76 / 100</div>
  </div>
  <!-- bottom center: Resonance, slots -->
  <div style="position:absolute;left:50%;bottom:52px;transform:translateX(-50%);display:flex;flex-direction:column;align-items:center">
    <div style="display:flex;gap:12px;margin-bottom:18px">{pips}</div>
    <div style="display:flex;gap:28px;align-items:flex-end">
      <div style="margin-bottom:20px">{slot_html("support", "mote", "icon_mote", "", "Mote", (0.4, ""), size=72)}</div>
      {slot_html("offense", "fire", "icon_fireball", "Q", "Fireball")}
      {slot_html("support", "water", "icon_waterjet", "E", "Water Jet", (0.55, "1.6"))}
      {slot_html("defense", "water", "icon_bubble", "R", "Bubble")}
      <div style="margin-bottom:20px;position:relative">{slot_html("support", "dodge", "icon_dodge", "", "Dodge", size=72).replace('class="slot"', 'class="slot"')}
        <div class="key" style="position:absolute;left:-14px;top:-10px;width:auto;padding:0 8px;height:30px;border-radius:8px;background:{CREAM};border:3px solid {INK};color:{INK};font:15px Komika;display:flex;align-items:center">SPACE</div></div>
    </div>
  </div>
  <!-- bottom right: hints -->
  <div class="out2" style="position:absolute;right:36px;bottom:40px;font-size:16px;font-weight:bold;text-align:right;line-height:1.6;opacity:.9">
    Tab &nbsp;switch target<br>F &nbsp;interact</div>
</div>
<div class="notes">
<h2>Combat HUD — notes</h2>
<p>Laid out at the 1920×1080 reference; the Unity canvas scales with the screen (match 0.5), so these pixel sizes are canvas units. Built by <code>Magus &gt; UI &gt; Build Combat HUD</code>; sprites by <code>tools/art/hud_art.py</code>.</p>
<table>
<tr><th>Role</th><th>Font</th><th>Size</th><th>Used for</th></tr>
<tr><td>Word</td><td>Komika Axis, ink outline</td><td>48–56</td><td>COUNTER, PERFECT, STEAM over enemies</td></tr>
<tr><td>Heading</td><td>Komika Axis</td><td>28</td><td>Room 3 / 7, Aether, cooldown numbers (34 in a big slot)</td></tr>
<tr><td>Value</td><td>Komika Axis</td><td>20–22</td><td>HP number, key caps</td></tr>
<tr><td>Label</td><td>Liberation Sans Bold, ink outline</td><td>16–18</td><td>Spell names, intent names, Fragment name, hints</td></tr>
<tr><td>Smallest</td><td>Liberation Sans Bold</td><td>14</td><td>Nothing smaller anywhere on the HUD</td></tr>
</table>
<p><b>Kinds are shapes, elements are colors.</b> A slot's frame shape is its kind (pointed badge Offense, shield Defense, round seal Support); its outline color is its element. The intent icon over an enemy is the same shape language (sword, shield, spiral) in the enemy's element, inside a ring that fills through the windup. Area attacks also paint a telegraph on the ground. The current target has a white ring on the ground.</p>
<p><b>Resonance</b>: three gold gems above the slots; at three, the prepared slots get a gold glow until the Empowered cast. <b>Cooldown</b>: a dark sweep with the seconds left. The Mote and Dodge are the smaller round slots either side.</p>
<p>Over each enemy, from the top: intent ring and icon (only while it has an intent), intent name, statuses and Poise pips, HP bar. Markers are screen-space, so they keep their size at any distance (readable at 20 m).</p>
</div>
<script>
  // Fit the 1920x1080 frame to the window for viewing; the notes scroll below it.
  function fit() {{ const s = Math.min(1, document.documentElement.clientWidth / 1920); for (const id of ["hud"]) document.getElementById(id).style.transform = `scale(${{s}})`;
    document.getElementById("hud").style.marginBottom = (1080 * s - 1080) + "px"; }}
  addEventListener("resize", fit); fit();
</script>
</body></html>'''


# ------------------------------------------------------------------------------------------------

def browser():
    b = next((p for p in BROWSERS if os.path.exists(p)), None)
    if b is None:
        raise SystemExit("Edge or Chrome is needed to draw the sprites.")
    return b


def render(html_path, png_path, width, height, scale):
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as profile:
        subprocess.run([browser(), "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={profile}",
                        f"--force-device-scale-factor={scale}", "--default-background-color=00000000",
                        "--allow-file-access-from-files",
                        f"--window-size={width},{height}", f"--screenshot={png_path}",
                        "file:///" + html_path.replace("\\", "/")], check=True, timeout=120,
                       stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        for _ in range(100):
            if os.path.exists(png_path) and os.path.getsize(png_path) > 0:
                break
            time.sleep(0.1)
        time.sleep(0.5)


def write_sprites(names, out):
    wanted = {k: v for k, v in sprites().items() if not names or k in names}
    page_width, x, y, row = 1200, 0, 0, 0
    cells, html = {}, []
    for name, (w, h, body) in wanted.items():
        if x + w > page_width:
            x, y, row = 0, y + row + 4, 0
        cells[name] = (x, y, w, h)
        html.append(f'<svg style="position:absolute;left:{x}px;top:{y}px;overflow:visible" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{body}</svg>')
        x, row = x + w + 4, max(row, h)
    page_height = y + row
    with tempfile.TemporaryDirectory() as folder:
        html_path, png_path = os.path.join(folder, "sheet.html"), os.path.join(folder, "sheet.png")
        with open(html_path, "w", encoding="utf-8") as f:
            f.write('<!doctype html><meta charset="utf-8"><style>body{margin:0;background:transparent}</style>' + "".join(html))
        render(html_path, png_path, page_width, page_height + 100, SCALE)
        sheet = Image.open(png_path).convert("RGBA")
    os.makedirs(out, exist_ok=True)
    for name, (x, y, w, h) in cells.items():
        sprite = sheet.crop((x * SCALE, y * SCALE, (x + w) * SCALE, (y + h) * SCALE))
        if sprite.getbbox() is None:
            raise SystemExit(f"{name} came out empty.")
        sprite.save(os.path.join(out, name + ".png"), optimize=True)
    print(f"{len(cells)} sprites in {out}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("names", nargs="*")
    ap.add_argument("--mockup", action="store_true", help="write Docs/Mockups/hud.html (and hud.png) instead")
    ap.add_argument("--out", default=os.path.join(ROOT, "magus-unity", "Assets", "Magus", "Art", "UI"))
    a = ap.parse_args()
    if a.mockup:
        path = os.path.join(ROOT, "Docs", "Mockups", "hud.html")
        with open(path, "w", encoding="utf-8") as f:
            f.write(mockup_html())
        png = os.path.join(ROOT, "Docs", "Mockups", "hud.png")
        render(path, png, 1940, 1400, 1)
        Image.open(png).convert("RGB").crop((0, 0, 1920, 1080)).save(png, optimize=True)
        print("wrote", path)
        return
    write_sprites(a.names, a.out)


if __name__ == "__main__":
    main()
