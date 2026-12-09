"""
Generates Docs/Schema_Versailles.pdf: expanded floor plan with scale, zoning & routes,
12 interactive fountains / valves, Palace interior (Galerie Basse & Galerie des Glaces),
prefab catalog, and links.

Coordinates match Assets/Scripts/Editor/SceneBuilder.cs (1 Unity unit = 1 m):
  x -> north (right on the plan), z -> west (up on the plan, towards the Grand Canal).
Background: orthographic top view rendered by Unity (Versailles > 5. Capture documentation images).

Usage:  python3 Docs/make_schema_pdf.py [build_url] [repo_url]
"""
import sys
import os
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import matplotlib.patches as mp
from matplotlib.backends.backend_pdf import PdfPages
import matplotlib.image as mpimg

HERE = os.path.dirname(os.path.abspath(__file__))
IMG = os.path.join(HERE, "img")
OUT = os.path.join(HERE, "Schema_Versailles.pdf")

BUILD_URL = sys.argv[1] if len(sys.argv) > 1 else "https://arty-cpu.github.io/VersaillesGardens/"
REPO_URL = sys.argv[2] if len(sys.argv) > 2 else "https://github.com/ARTY-cpu/VersaillesGardens"
AUTHORS = os.environ.get("VERSAILLES_AUTHORS", "Arthur Magnette · Alexandre Chauvin · Enzo Scandolera")

# Matches ScreenshotTool.cs orthographic capture: x [-245, 165], z [-35, 525]
EXTENT = [-245, 165, -35, 525]
A4 = (8.27, 11.69)
GOLD = "#b8892c"
INK = "#1d2330"

ZONES = [
    ("Z0", "Galerie Basse & Galerie des Glaces (0 / +6.35 m)", (-40, -20, 40, 0), "#c62828"),
    ("Z1", "Terrasse du Château (0 m)", (-60, 0, 60, 10), "#e6c34a"),
    ("Z2", "Parterre d'Eau (0 m)", (-60, 10, 60, 87), "#3c8dd6"),
    ("Z3", "Degrés de Latone (0 → −6 m)", (-60, 87, 60, 110), "#d6553c"),
    ("Z4", "Bassin & Parterre de Latone (−6 m)", (-60, 110, 60, 231), "#4caf50"),
    ("Z5", "Parterre du Nord (0 m)", (60, -20, 150, 90), "#00897b"),
    ("Z6", "Parterre du Midi (0 m)", (-140, -20, -60, 90), "#fb8c00"),
    ("Z7", "Parterre de l'Orangerie (−10 m)", (-230, -10, -140, 100), "#8e24aa"),
    ("Z8", "Allée Royale / Tapis Vert (−10 m)", (-40, 231, 40, 390), "#2e7d32"),
    ("Z9", "Bassin d'Apollon (−10 m)", (-60, 390, 60, 510), "#1565c0"),
]

VALVES = [
    ("V1", "North Basin (Parterre d'Eau)", (6.6, 45)),
    ("V2", "South Basin (Parterre d'Eau)", (-6.6, 45)),
    ("V3", "Latona Fountain", (0, 129)),
    ("V4", "North Lizard Basin", (30, 197.5)),
    ("V5", "South Lizard Basin", (-30, 197.5)),
    ("V6", "East Crown Basin (Nord)", (95.5, 20)),
    ("V7", "West Crown Basin (Nord)", (95.5, 70)),
    ("V8", "Pyramid Fountain (Nord)", (127.5, 45)),
    ("V9", "South Parterre East Basin", (-90.5, 20)),
    ("V10", "South Parterre West Basin", (-90.5, 70)),
    ("V11", "Orangerie Basin", (-171, 45)),
    ("V12", "Apollo Fountain", (0, 421)),
]

FOUNTAINS = [
    (30, 45), (-30, 45), (0, 150), (30, 210), (-30, 210),
    (105, 20), (105, 70), (138, 45),
    (-100, 20), (-100, 70), (-188, 45), (0, 445),
]


def save(pdf, fig):
    pdf.savefig(fig)
    plt.close(fig)


def base_plan(ax, alpha=1.0, title=None):
    path = os.path.join(IMG, "plan_topview.png")
    if os.path.exists(path):
        try:
            ax.imshow(mpimg.imread(path), extent=EXTENT, alpha=alpha, zorder=0)
        except Exception:
            pass
    ax.set_xlim(EXTENT[0], EXTENT[1])
    ax.set_ylim(EXTENT[2], EXTENT[3])
    ax.set_aspect("equal")
    ax.set_xticks(range(-240, 161, 40))
    ax.set_yticks(range(-20, 521, 40))
    ax.tick_params(labelsize=6)
    ax.set_xlabel("x (m)  —  south ←   |   north →", fontsize=7)
    ax.set_ylabel("z (m)  —  west, towards the Grand Canal →", fontsize=7)
    ax.grid(color="gray", alpha=0.25, lw=0.4)
    if title:
        ax.set_title(title, fontsize=10.5, color=INK, fontweight="bold")
    # 100 m scale bar
    x0, y0 = -235, -22
    for i in range(5):
        ax.add_patch(mp.Rectangle((x0 + i * 20, y0), 20, 5, facecolor="black" if i % 2 == 0 else "white", edgecolor="black", lw=0.5, zorder=5))
    ax.text(x0, y0 + 7, "0", fontsize=6, zorder=5)
    ax.text(x0 + 100, y0 + 7, "100 m", fontsize=6, ha="center", zorder=5)
    # North arrow (+x)
    ax.annotate("", xy=(155, 505), xytext=(125, 505), arrowprops=dict(arrowstyle="-|>", color="black", lw=1.2), zorder=6)
    ax.text(140, 512, "N", fontsize=8, ha="center", fontweight="bold", zorder=6)


def page_title(pdf):
    fig = plt.figure(figsize=A4)
    fig.text(0.08, 0.92, "Château & Gardens of Versailles", fontsize=24, color=INK, fontweight="bold")
    fig.text(0.08, 0.888, "Galerie des Glaces · Parterres d'Eau, Nord & Midi · Orangerie · Latone · Apollon",
             fontsize=11.5, color=GOLD)
    fig.text(0.08, 0.862, AUTHORS, fontsize=9.5, color=INK)
    body = (
        "Expanded Space & Historical Grounding\n"
        "• Palace Interior: Open central terrace portals lead into the vaulted marble Galerie Basse (y = 0 m)\n"
        "  and an Imperial Double Staircase rising to the Galerie des Glaces (y = +6.35 m, 72 × 10.9 × 10.6 m)\n"
        "  with 17 glazed arched windows facing 17 mirrored arcades, flanked by Salons de la Guerre & de la Paix.\n"
        "• Missing Gardens & Fountains added (12 interactive fountains total):\n"
        "    - Parterre du Nord (y = 0 m): broderie lawns, 2 Crown Basins & Girardon's Pyramid Fountain.\n"
        "    - Parterre du Midi (y = 0 m) & Orangerie (y = −10 m): 2 Midi Basins, Escaliers des Cent-Marches,\n"
        "      Mansart's Orangerie arcade, orange tree avenues & Grand Bassin de l'Orangerie (Ø 28 m).\n"
        "    - Allée Royale (Tapis Vert) & Bassin d'Apollon (y = −10 m): walkable lawn promenade to Tuby's\n"
        "      gilded Chariot of Apollo with triple monumental plumes overlooking the Grand Canal.\n\n"
        "Rendering Improvements (Built-in RP, WebGL 2.0 safe)\n"
        "• Upgraded LowPoly/Flat PBR shader with per-face metallic (gold, bronze, iron) & baked Vertex AO.\n"
        "• Upgraded LowPoly/Water shader with Fresnel reflections, layered waves & sun sparkle.\n"
        "• Dedicated LowPoly/Mirror (357-pane bevel grid + ReflectionProbe) & LowPoly/Glass shaders.\n"
        "• Lightweight ACES Filmic tonemapping, warm bloom & vignette (LowPolyPostFX, toggle with P)."
    )
    fig.text(0.08, 0.835, body, fontsize=8.8, va="top", color=INK, linespacing=1.45)
    for idx, (fname, rect) in enumerate([("view_galerie_des_glaces.png", [0.08, 0.06, 0.40, 0.28]),
                                         ("view_aerial.png", [0.52, 0.06, 0.40, 0.28])]):
        p = os.path.join(IMG, fname)
        if os.path.exists(p):
            try:
                ax = fig.add_axes(rect)
                ax.imshow(mpimg.imread(p)); ax.axis("off")
                ax.set_title("Galerie des Glaces" if idx == 0 else "Expanded Estate (Aerial)", fontsize=8)
            except Exception:
                pass
    save(pdf, fig)


def page_plan_and_zones(pdf):
    fig = plt.figure(figsize=A4)
    ax = fig.add_axes([0.09, 0.06, 0.62, 0.88])
    base_plan(ax, alpha=0.72, title="Page 2 — Master Floor Plan, Levels & Zoning")
    for zid, name, (x0, z0, x1, z1), col in ZONES:
        ax.add_patch(mp.Rectangle((x0, z0), x1 - x0, z1 - z0, facecolor=col, alpha=0.14, edgecolor=col, lw=1.1, zorder=2))
        ax.text((x0 + x1) * 0.5, (z0 + z1) * 0.5, zid, fontsize=7.5, color=col, fontweight="bold", ha="center", va="center", zorder=7,
                bbox=dict(facecolor="white", alpha=0.85, lw=0, pad=1))
    tx = fig.add_axes([0.73, 0.06, 0.25, 0.88]); tx.axis("off")
    lines = ["Zones & Levels"] + [f"{z[0]}  {z[1]}" for z in ZONES] + [
        "", "Stair Connections",
        "• Imperial Staircase:\n   0 → +6.35 m (inside)",
        "• Degrés de Latone:\n   0 → −6 m (z = 90..108)",
        "• Apollo Stairs:\n   −6 → −10 m (z = 230..242)",
        "• Cent-Marches (×2):\n   0 → −10 m (x = −140..−170)",
        "", "Estate Footprint",
        "≈ 380 m (N–S) × 530 m (E–W)",
        "Scale: 1 Unity unit = 1 m",
    ]
    tx.text(0, 1, "\n".join(lines), fontsize=7.6, va="top", color=INK, linespacing=1.42)
    save(pdf, fig)


def page_fountains(pdf):
    fig = plt.figure(figsize=A4)
    ax = fig.add_axes([0.09, 0.06, 0.62, 0.88])
    base_plan(ax, alpha=0.62, title="Page 3 — All 12 Interactive Fountains & Valves")
    for vid, name, (x, z) in VALVES:
        ax.plot(x, z, marker="D", ms=7, color="#ff8f00", mec="black", zorder=8)
        ax.text(x + 6, z + 5, vid, fontsize=6.8, fontweight="bold", zorder=9,
                bbox=dict(facecolor="white", alpha=0.85, lw=0, pad=0.8))
    for x, z in FOUNTAINS:
        ax.add_patch(mp.Circle((x, z), 7, facecolor="#29b6f6", edgecolor="black", alpha=0.75, zorder=7))
    tx = fig.add_axes([0.73, 0.06, 0.25, 0.88]); tx.axis("off")
    lines = ["12 Interactive Valves", "(aim + E or left click)", ""] + [f"{v[0]:3s} {v[1]}" for v in VALVES] + [
        "", "Team Calibration",
        "3 people × 5 h/wk × 8 wks",
        "≈ 120 person-hours total:",
        "• Rendering/Shaders: ~28 h",
        "• Missing Gardens:   ~52 h",
        "• Palace Interior:   ~35 h",
        "• QA, WebGL & Docs:  ~10 h",
    ]
    tx.text(0, 1, "\n".join(lines), fontsize=7.6, va="top", color=INK, linespacing=1.42)
    save(pdf, fig)


def page_gallery(pdf):
    fig = plt.figure(figsize=A4)
    fig.text(0.08, 0.94, "Page 4 — New Landmark Views & Links", fontsize=16, fontweight="bold", color=INK)
    fig.text(0.08, 0.905, f"WebGL: {BUILD_URL}   |   Git: {REPO_URL}", fontsize=8.5, color="#1a4fa0")
    views = [
        ("view_galerie_des_glaces.png", "Galerie des Glaces (72 m, 17 windows & mirrors)"),
        ("view_parterre_nord.png", "Parterre du Nord — Crown Basins & Pyramid Fountain"),
        ("view_orangerie.png", "Parterre du Midi, Cent-Marches & Orangerie"),
        ("view_apollo.png", "Allée Royale (Tapis Vert) & Bassin d'Apollon"),
    ]
    rects = [[0.06, 0.50, 0.42, 0.34], [0.52, 0.50, 0.42, 0.34],
             [0.06, 0.08, 0.42, 0.34], [0.52, 0.08, 0.42, 0.34]]
    for (fname, title), rect in zip(views, rects):
        p = os.path.join(IMG, fname)
        ax = fig.add_axes(rect)
        if os.path.exists(p):
            try:
                ax.imshow(mpimg.imread(p))
            except Exception:
                pass
        ax.axis("off")
        ax.set_title(title, fontsize=8.5, color=INK)
    save(pdf, fig)


def main():
    with PdfPages(OUT) as pdf:
        page_title(pdf)
        page_plan_and_zones(pdf)
        page_fountains(pdf)
        page_gallery(pdf)
        pdf.infodict()["Title"] = "Château & Gardens of Versailles — Expanded Master Plan"
    print("Written", OUT)


if __name__ == "__main__":
    main()
