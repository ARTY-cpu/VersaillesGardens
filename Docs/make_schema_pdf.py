"""
Generates Docs/Schema_Versailles.pdf: floor plan with scale, zoning & routes,
interaction points / points of interest, prefab list located on the plan, and links.

Coordinates are the same as Assets/Scripts/Editor/SceneBuilder.cs (1 Unity unit = 1 m):
  x -> north (right on the plan), z -> west (up on the plan, towards the Grand Canal).
The background is an orthographic top view rendered by Unity (Versailles > 5. Capture documentation images).

Usage:  python Docs/make_schema_pdf.py [build_url] [repo_url]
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

BUILD_URL = sys.argv[1] if len(sys.argv) > 1 else "https://<user>.github.io/<repo>/  (to fill in)"
REPO_URL = sys.argv[2] if len(sys.argv) > 2 else "https://github.com/<user>/<repo>  (to fill in)"
AUTHORS = os.environ.get("VERSAILLES_AUTHORS", "Group members: ______________________")

EXTENT = [-70, 70, -25, 240]
A4 = (8.27, 11.69)
GOLD = "#b8892c"
INK = "#1d2330"

ZONES = [
    ("Z1", "Terrasse du Château", (-60, -20, 60, 10), "#e6c34a"),
    ("Z2", "Parterre d'Eau", (-60, 10, 60, 87), "#3c8dd6"),
    ("Z3", "Degrés de Latone", (-60, 87, 60, 110), "#d6553c"),
    ("Z4", "Bassin de Latone", (-60, 110, 60, 192), "#4caf50"),
    ("Z5", "Parterre de Latone", (-60, 192, 60, 231), "#9c5bd6"),
]

VALVES = [
    ("V1", "North Basin", (6.6, 45)),
    ("V2", "South Basin", (-6.6, 45)),
    ("V3", "Latona Fountain", (0, 129)),
    ("V4", "North Lizard Basin", (30, 197.5)),
    ("V5", "South Lizard Basin", (-30, 197.5)),
]
FOUNTAINS = [(30, 45), (-30, 45), (0, 150), (30, 210), (-30, 210)]


_page = [0]


def save(pdf, fig):
    pdf.savefig(fig)
    prev = os.environ.get("SCHEMA_PREVIEW_DIR")
    if prev:
        _page[0] += 1
        fig.savefig(os.path.join(prev, f"page{_page[0]}.png"), dpi=80)
    plt.close(fig)


def statue_positions():
    pts = []
    for s in (1, -1):
        for x in (20, 40):
            pts += [(x * s, 19.5), (x * s, 70.5)]
        for z in (32, 58):
            pts += [(9.5 * s, z), (50.5 * s, z)]
    return pts


def base_plan(ax, alpha=1.0, title=None):
    path = os.path.join(IMG, "plan_topview.png")
    if os.path.exists(path):
        ax.imshow(mpimg.imread(path), extent=EXTENT, alpha=alpha, zorder=0)
    ax.set_xlim(EXTENT[0], EXTENT[1])
    ax.set_ylim(EXTENT[2], EXTENT[3])
    ax.set_aspect("equal")
    ax.set_xticks(range(-60, 61, 20))
    ax.set_yticks(range(-20, 241, 20))
    ax.tick_params(labelsize=6)
    ax.set_xlabel("x (m)  -  north →", fontsize=7)
    ax.set_ylabel("z (m)  -  west, towards the Grand Canal →", fontsize=7)
    ax.grid(color="white", alpha=0.25, lw=0.4)
    if title:
        ax.set_title(title, fontsize=11, color=INK, fontweight="bold")
    # scale bar 0-50 m
    x0, y0 = -64, -20
    for i in range(5):
        ax.add_patch(mp.Rectangle((x0 + i * 10, y0), 10, 2, facecolor="black" if i % 2 == 0 else "white", edgecolor="black", lw=0.5, zorder=5))
    ax.text(x0, y0 + 3, "0", fontsize=6, zorder=5)
    ax.text(x0 + 50, y0 + 3, "50 m", fontsize=6, ha="center", zorder=5)
    ax.text(x0 + 25, y0 - 3.5, "Scale: 1 Unity unit = 1 m", fontsize=6, ha="center", zorder=5,
            bbox=dict(facecolor="white", alpha=0.8, lw=0))
    # north arrow (north is +x, i.e. to the right)
    ax.annotate("", xy=(66, 232), xytext=(54, 232), arrowprops=dict(arrowstyle="-|>", color="black", lw=1.2), zorder=6)
    ax.text(60, 235, "N", fontsize=8, ha="center", fontweight="bold", zorder=6)


def page_title(pdf):
    fig = plt.figure(figsize=A4)
    fig.text(0.08, 0.92, "Gardens of Versailles", fontsize=28, color=INK, fontweight="bold")
    fig.text(0.08, 0.885, "Parterre d'Eau · Latona Stairs · Latona Fountain — schema of the space",
             fontsize=13, color=GOLD)
    fig.text(0.08, 0.86, AUTHORS, fontsize=10, color=INK)
    body = (
        "Chosen space\n"
        "The entrance to the Gardens of Versailles along the main axis: from the palace terrace,\n"
        "through the two mirror pools of the Parterre d'Eau, down the Latona stairs (6 m drop) to the\n"
        "Latona Fountain and the two Lizard Basins of the Latona parterre. The Royal Walk, the Apollo\n"
        "Fountain and the Grand Canal are modelled as a non-walkable vista beyond a closed gate.\n\n"
        "Scale and dimensions (simplified, low poly)\n"
        "1 Unity unit = 1 m. Base module 2 m × 2 m; floors in 10 m × 10 m tiles (5 × 5 modules).\n"
        "Visitable area: x −60…60 m, z −20…231 m (≈ 120 m × 250 m) on two levels:\n"
        "   terrace level y = 0 m (palace terrace + Parterre d'Eau), lower level y = −6 m (Latona parterre).\n"
        "Pools of the Parterre d'Eau: 40 m × 50 m each. Latona basin: oval 38 m × 30 m.\n"
        "Stairs: 20 risers of 0.30 m, treads of 0.90 m (flights 20 m wide in the centre, 6 m on the sides).\n"
        "The axis can be walked from end to end in about 1 minute; a full visit takes 3–5 minutes.\n\n"
        "Pages\n"
        "  1. This page          2. Floor plan with scale and levels\n"
        "  3. Zoning, entrances and main routes          4. Interaction points and points of interest\n"
        "  5. Prefab kit located on the plan          6. Prefab list          7. Links (build & repository)"
    )
    fig.text(0.08, 0.83, body, fontsize=9.5, va="top", color=INK, linespacing=1.55)
    p = os.path.join(IMG, "view_aerial.png")
    if os.path.exists(p):
        ax = fig.add_axes([0.08, 0.06, 0.84, 0.42])
        ax.imshow(mpimg.imread(p)); ax.axis("off")
        ax.set_title("Aerial view of the Unity scene (low poly, all models generated by our own scripts)", fontsize=8)
    save(pdf, fig)


def page_plan(pdf):
    fig = plt.figure(figsize=A4)
    ax = fig.add_axes([0.1, 0.05, 0.62, 0.9])
    base_plan(ax, title="Page 2 - Floor plan (orthographic top view of the scene)")
    labels = [
        (0, -10, "PALACE\n(garden front)"), (0, 5, "Terrace  y = 0"),
        (30, 45, "North pool"), (-30, 45, "South pool"),
        (0, 99, "Stairs  0 → −6 m"), (0, 150, "Latona\nFountain"),
        (35, 125, "Lawn"), (-35, 125, "Lawn"), (35, 175, "Lawn"), (-35, 175, "Lawn"),
        (30, 222, "Lizard"), (-30, 222, "Lizard"), (0, 236, "Gate → Royal Walk"),
    ]
    for x, z, t in labels:
        ax.text(x, z, t, fontsize=6.5, ha="center", va="center", zorder=7,
                bbox=dict(facecolor="white", alpha=0.75, lw=0, pad=1.2))
    tx = fig.add_axes([0.74, 0.05, 0.24, 0.9]); tx.axis("off")
    tx.text(0, 1, (
        "Levels\n"
        "• y = 0 m : terrace\n   z −20 … 90\n"
        "• y = −6 m : Latona\n   parterre, z 90 … 231\n"
        "• y = −10 m : vista\n   (not walkable)\n\n"
        "Limits of the model\n"
        "• West : balustrade\n   and closed gate\n   at z = 231\n"
        "• North / South :\n   tall hedges at\n   x = ±60.7 with\n   gated arches\n"
        "• East : palace\n   façade (not\n   enterable)\n\n"
        "Main dimensions\n"
        "• Pools 40 × 50 m\n• Latona basin\n   38 × 30 m\n• Lizard basins\n   Ø 14 m\n"
        "• Lawns 30 × 30 m\n• Stair flights\n   20 m and 2 × 6 m\n   wide, 18 m long"
    ), fontsize=8, va="top", color=INK, linespacing=1.35)
    save(pdf, fig)


def page_zoning(pdf):
    fig = plt.figure(figsize=A4)
    ax = fig.add_axes([0.1, 0.05, 0.62, 0.9])
    base_plan(ax, alpha=0.55, title="Page 3 - Zoning, entrances and main routes")
    for zid, name, (x0, z0, x1, z1), col in ZONES:
        ax.add_patch(mp.Rectangle((x0, z0), x1 - x0, z1 - z0, facecolor=col, alpha=0.18, edgecolor=col, lw=1.2, zorder=2))
        ax.text(x0 + 2, z1 - 3, zid, fontsize=8, color=col, fontweight="bold", va="top", zorder=7,
                bbox=dict(facecolor="white", alpha=0.85, lw=0, pad=1))
    route = dict(color="#c62828", lw=2.2, zorder=6)
    arrow = dict(arrowstyle="-|>", color="#c62828", lw=2.2)
    # main axis
    ax.annotate("", xy=(0, 128), xytext=(0, 6), arrowprops=arrow, zorder=6)
    # loops around the pools
    for s in (1, -1):
        ax.plot([5 * s, 5 * s, 55 * s, 55 * s, 5 * s], [12, 78, 78, 12, 12], ls="--", **{**route, "lw": 1.3})
        ax.annotate("", xy=(53 * s, 112), xytext=(53 * s, 82), arrowprops=dict(arrowstyle="-|>", color="#c62828", lw=1.3), zorder=6)
        ax.plot([53 * s, 53 * s, 30 * s], [112, 197, 197], ls="--", **{**route, "lw": 1.3})
        ax.annotate("", xy=(26 * s, 197), xytext=(8 * s, 150), arrowprops=dict(arrowstyle="-|>", color="#c62828", lw=1.3), zorder=6)
    # ring around Latona
    import numpy as np
    t = np.linspace(0, 2 * np.pi, 80)
    ax.plot(23 * np.cos(t), 150 + 18 * np.sin(t), ls="--", **{**route, "lw": 1.3})
    # entrance / spawn
    ax.plot(0, 4, marker="*", ms=14, color="#ffd54f", mec="black", zorder=8)
    ax.text(3, -1, "ENTRANCE\n(spawn point)", fontsize=6.5, zorder=8, fontweight="bold",
            bbox=dict(facecolor="white", alpha=0.85, lw=0))
    for x, z in [(0, 99), (53, 99), (-53, 99)]:
        ax.plot(x, z, marker="s", ms=6, color="#ff7043", mec="black", zorder=8)
    for x, z in [(60.7, 50), (-60.7, 50), (60.7, 170), (-60.7, 170), (0, 230.6)]:
        ax.plot(x, z, marker="X", ms=8, color="black", zorder=8)
    tx = fig.add_axes([0.74, 0.05, 0.24, 0.9]); tx.axis("off")
    lines = ["Zones (shown in the HUD)"]
    for zid, name, _, _ in ZONES:
        lines.append(f"{zid}  {name}")
    lines += ["", "Symbols",
              "★  entrance: the visitor",
              "    starts on the palace",
              "    terrace, facing west",
              "■  stair connections",
              "    between the levels",
              "✕  closed gates (limits",
              "    of the visitable area)",
              "", "Routes",
              "━▶ main axis: terrace →",
              "    central alley → central",
              "    stairs → Latona valve",
              "┄  secondary routes: loops",
              "    around the pools, side",
              "    stairs, ring around",
              "    Latona, Lizard Basins"]
    tx.text(0, 1, "\n".join(lines), fontsize=8, va="top", color=INK, linespacing=1.4)
    save(pdf, fig)


def page_interaction(pdf):
    fig = plt.figure(figsize=A4)
    ax = fig.add_axes([0.1, 0.05, 0.62, 0.9])
    base_plan(ax, alpha=0.6, title="Page 4 - Interaction points and points of interest")
    for vid, name, (x, z) in VALVES:
        ax.plot(x, z, marker="D", ms=9, color="#ff8f00", mec="black", zorder=8)
        ax.text(x + (3 if x >= 0 else -3), z + 3, vid, fontsize=8, fontweight="bold", ha="left" if x >= 0 else "right", zorder=8,
                bbox=dict(facecolor="white", alpha=0.85, lw=0, pad=1))
    for x, z in FOUNTAINS:
        ax.add_patch(mp.Circle((x, z), 4, facecolor="#29b6f6", edgecolor="black", alpha=0.8, zorder=7))
    for x, z in statue_positions():
        ax.plot(x, z, marker="^", ms=5, color="#5d4037", mec="white", zorder=7)
    pois = [("P1", (0, 4), "Palace garden front"), ("P2", (0, 60), "View down the axis"),
            ("P3", (0, 92), "Top of the Latona stairs"), ("P4", (0, 150), "Latona & the frogs"),
            ("P5", (0, 226), "Gate: vista to the Grand Canal")]
    for pid, (x, z), _ in pois:
        ax.text(x - 14, z, pid, fontsize=7.5, color="white", fontweight="bold", ha="center", va="center", zorder=9,
                bbox=dict(boxstyle="circle", facecolor="#6a1b9a", lw=0))
    tx = fig.add_axes([0.74, 0.05, 0.24, 0.9]); tx.axis("off")
    lines = ["Interaction verb: ACTIVATE", "", "◆ Fountaineer's valves",
             "(aim + E or left click):"]
    for vid, name, _ in VALVES:
        lines.append(f"  {vid}  {name}")
    lines += ["", "● Fountain that starts:",
              "  jets, water sound,",
              "  minimap icon turns blue", "",
              "▲ Bronze statues (16)", "", "Points of interest"]
    for pid, _, t in pois:
        lines.append(f"  {pid}  {t}")
    lines += ["", "Each valve has a floating", "gold marker and an orange", "icon on the minimap until", "it is opened."]
    tx.text(0, 1, "\n".join(lines), fontsize=8, va="top", color=INK, linespacing=1.4)
    save(pdf, fig)


def page_modules(pdf):
    fig = plt.figure(figsize=A4)
    ax = fig.add_axes([0.1, 0.05, 0.62, 0.9])
    base_plan(ax, alpha=0.35, title="Page 5 - Prefab kit located on the plan")
    def line(xs, zs, col, lw=2.5, ls="-"):
        ax.plot(xs, zs, color=col, lw=lw, ls=ls, zorder=5, solid_capstyle="butt")
    C = {"K05": "#6d4c41", "K06": "#ffffff", "K08": "#1b5e20", "K09": "#00e676", "K10": "#000000",
         "K11": "#7cb342", "K12": "#e53935", "K13": "#90a4ae", "K15": "#1e88e5", "K16": "#fbc02d"}
    # retaining wall K05 + balustrade K06
    for a, b in [(-60, -56), (-50, -10), (10, 50), (56, 60)]:
        line([a, b], [90.5, 90.5], C["K05"], 4); line([a, b], [89.6, 89.6], C["K06"], 1.5)
    line([-60, -2], [230.6, 230.6], C["K06"], 1.5); line([2, 60], [230.6, 230.6], C["K06"], 1.5)
    line([-60, 60], [231.5, 231.5], C["K05"], 3)
    # hedges K08 + arches K09 + gates K10
    for s in (1, -1):
        line([60.7 * s] * 2, [-20, 230], C["K08"], 3)
        for z in (50, 170):
            line([60.7 * s] * 2, [z - 2, z + 2], C["K09"], 5)
            ax.plot(60.7 * s, z, marker="s", ms=4, color=C["K10"], zorder=6)
    ax.plot([-2, 2], [230.6, 230.6], color=C["K10"], lw=4, zorder=6)
    # stairs K12
    for x0, x1 in [(-10, 10), (50, 56), (-56, -50)]:
        ax.add_patch(mp.Rectangle((x0, 90), x1 - x0, 18, facecolor=C["K12"], alpha=0.55, edgecolor=C["K12"], zorder=5))
    # pools K13/K14/K15
    for s in (1, -1):
        x0, x1 = sorted((10 * s, 50 * s))
        ax.add_patch(mp.Rectangle((x0, 20), x1 - x0, 50, facecolor=C["K15"], alpha=0.35, edgecolor=C["K13"], lw=3, zorder=5))
    # lawns K03 + low hedges K11
    for s in (1, -1):
        for z0 in (110, 160):
            x0, x1 = sorted((20 * s, 50 * s))
            ax.add_patch(mp.Rectangle((x0, z0), x1 - x0, 30, facecolor="none", edgecolor=C["K11"], lw=2, zorder=5))
    # facade K16/K17
    line([-40, 40], [0, 0], C["K16"], 4)
    for s in (1, -1):
        line([40 * s] * 2, [-20, 0], C["K16"], 4)
        line([40 * s, 70 * s], [-20, -20], C["K16"], 4)
    line([-6, 6], [0.8, 0.8], "#ff6f00", 4)
    tags = [("K01", -40, 35), ("K02", 25, 5), ("K03", 35, 125), ("K04", 66, 120),
            ("K05", -30, 93), ("K06", 30, 86), ("K07", 10, 86), ("K08", -57, 150), ("K09", 56, 50),
            ("K10", 0, 226), ("K11", -35, 145), ("K12", 0, 104), ("K13", -30, 17), ("K14", -51, 72),
            ("K15", -30, 45), ("K16", -25, -4), ("K17", 0, -4), ("K18", 0, -16),
            ("P01", 57, 70), ("P02", 66, 20), ("P03", 22, 83), ("P04", 20, 74), ("P05", -12, 83),
            ("P06", -7, 30), ("I01", 6.6, 49), ("I02", 0, 155), ("I03", 30, 214)]
    for t, x, z in tags:
        ax.text(x, z, t, fontsize=5.5, ha="center", va="center", zorder=9, fontweight="bold",
                bbox=dict(facecolor="#fff8e1", alpha=0.95, lw=0.3, edgecolor="black", pad=0.8))
    tx = fig.add_axes([0.74, 0.05, 0.24, 0.9]); tx.axis("off")
    tx.text(0, 1, (
        "Colour key\n"
        "brown  K05 retaining wall\n"
        "white   K06 balustrade\n"
        "d.green K08 tall hedge\n"
        "green   K09 hedge arch\n"
        "black   K10 iron gate\n"
        "l.green K11 low hedge\n"
        "red      K12 stair flights\n"
        "grey     K13/K14 pool rims\n"
        "blue     K15 water tiles\n"
        "yellow  K16 façade bays\n"
        "orange  K17 door bays\n\n"
        "Tags locate one example\n"
        "of every module; the full\n"
        "list with dimensions is on\n"
        "the next page.\n\n"
        "All modules snap to a 2 m\n"
        "grid (floors: 10 m tiles),\n"
        "so they fit with no gaps."
    ), fontsize=8, va="top", color=INK, linespacing=1.4, family="monospace")
    save(pdf, fig)


def page_prefab_table(pdf):
    rows = [
        ("K01", "Floor_Gravel_10x10", "10 × 10 m (5×5 modules)", "Floor: gravel walks"),
        ("K02", "Floor_Paving_10x10", "10 × 10 m", "Floor: palace terrace paving"),
        ("K03", "Floor_Lawn_10x10", "10 × 10 m, +0.1 m", "Floor: lawn parterres"),
        ("K04", "Floor_Forest_10x10", "10 × 10 m (scaled)", "Floor: woods outside the limits"),
        ("K05", "Wall_Retaining_2m", "2 × 6 × 1 m", "Wall: terrace retaining wall"),
        ("K06", "Balustrade_2m", "2 × 1.05 × 0.5 m", "Wall with openings (balusters)"),
        ("K07", "Balustrade_Post", "0.7 × 1.9 m", "Corner / end post with vase"),
        ("K08", "Hedge_Tall_2m", "2 × 3 × 1.4 m", "Wall: garden boundary"),
        ("K09", "Hedge_Arch_4m", "4 × 3.4 m, opening 2 × 2.5 m", "Wall with opening"),
        ("K10", "Gate_Iron_2m", "2 × 2.5 m", "Door: wrought-iron gate"),
        ("K11", "Hedge_Low_2m", "2 × 0.55 m", "Low wall: box hedge"),
        ("K12", "Stair_Flight_2m", "2 × 18 m, 20 × 0.30 m", "Stairs (+ smooth ramp collider)"),
        ("K13", "PoolRim_2m", "2 × 1 × 1.1 m", "Pool edge"),
        ("K14", "PoolRim_Corner", "1 × 1 m", "Pool corner"),
        ("K15", "Water_10x10", "10 × 10 m", "Pool bed + animated water"),
        ("K16", "Facade_Bay_Window_4m", "4 × 18.6 × 1.2 m", "Wall with windows (palace)"),
        ("K17", "Facade_Bay_Door_4m", "4 × 18.6 × 1.2 m", "Wall with door (palace)"),
        ("K18", "Palace_Body", "1 m unit (scaled)", "Palace volume / roof"),
        ("P01", "Yew_Cone_A / B", "Ø 2.3 × 4.6 m", "Furniture: clipped yews"),
        ("P02", "Tree_Round_A / B / C", "≈ 7 × 10 m", "Furniture: bosquet trees"),
        ("P03", "OrangeTree_Box", "1.2 × 4 m", "Furniture: orange tree in box"),
        ("P04", "Statue_Bronze_River / Nymph / Children", "1–2 m pedestals", "Furniture: statues"),
        ("P05", "Vase_Urn", "0.8 × 2.2 m", "Furniture: vase on pedestal"),
        ("P06", "Bench_Stone", "2.1 × 0.6 m", "Furniture: bench"),
        ("P07", "Vista_ApolloBasin", "90 × 60 m", "Vista (not walkable)"),
        ("I01", "Valve_Regard", "1.1 × 1.5 m", "INTERACTIVE: valve (verb: activate)"),
        ("I02", "Fountain_Latona", "38 × 30 m, 35 jets", "Interactive fountain"),
        ("I03", "Fountain_Lizard", "Ø 14 m, 7 jets", "Interactive fountain"),
        ("I04", "Fountain_Jet_Vertical / Arc", "-", "Water jet (column + droplets)"),
        ("I05", "Player", "capsule 1.8 m", "First-person visitor"),
    ]
    fig = plt.figure(figsize=A4)
    fig.text(0.06, 0.95, "Page 6 - Prefab list (Assets/Prefabs)", fontsize=14, fontweight="bold", color=INK)
    fig.text(0.06, 0.925, "All meshes are generated by our editor scripts (KitBuilder.cs, LowPolyMeshBuilder.cs): no store assets. "
             "Base module 2 m.", fontsize=8, color=INK)
    ax = fig.add_axes([0.04, 0.04, 0.92, 0.87]); ax.axis("off")
    table = ax.table(cellText=[list(r) for r in rows], colLabels=["ID", "Prefab", "Size", "Role"],
                     colWidths=[0.07, 0.38, 0.25, 0.32], loc="upper center", cellLoc="left")
    table.auto_set_font_size(False); table.set_fontsize(7.2); table.scale(1, 1.32)
    for (r, c), cell in table.get_celld().items():
        cell.set_edgecolor("#cccccc")
        if r == 0:
            cell.set_facecolor(INK); cell.set_text_props(color="white", fontweight="bold")
        elif rows[r - 1][0].startswith("I"):
            cell.set_facecolor("#fff3e0")
        elif rows[r - 1][0].startswith("P"):
            cell.set_facecolor("#f1f8e9")
    save(pdf, fig)


def page_links(pdf):
    fig = plt.figure(figsize=A4)
    fig.text(0.08, 0.9, "Page 7 - Links", fontsize=24, fontweight="bold", color=INK)
    fig.text(0.08, 0.84, "Interactive WebGL build", fontsize=12, color=GOLD, fontweight="bold")
    fig.text(0.08, 0.815, BUILD_URL, fontsize=12, color="#1a4fa0")
    fig.text(0.08, 0.76, "Repository (Unity project + README)", fontsize=12, color=GOLD, fontweight="bold")
    fig.text(0.08, 0.735, REPO_URL, fontsize=12, color="#1a4fa0")
    fig.text(0.08, 0.66, (
        "Quick summary\n"
        "• Locomotion: continuous first-person walking (WASD / ZQSD + mouse, Shift to walk faster).\n"
        "• Interaction verb: ACTIVATE — open the fountaineers' valves to start the Grandes Eaux.\n"
        "• Interface: area name + description, minimap with valve icons, coordinates and level,\n"
        "  reticle that turns into a gold ring on interactables, action prompt, objective list, help (H)."
    ), fontsize=10, va="top", color=INK, linespacing=1.6)
    for i, name in enumerate(["view_parterre_deau", "view_latona"]):
        p = os.path.join(IMG, name + ".png")
        if os.path.exists(p):
            ax = fig.add_axes([0.08, 0.3 - i * 0.25, 0.84, 0.24])
            ax.imshow(mpimg.imread(p)); ax.axis("off")
    save(pdf, fig)


def main():
    with PdfPages(OUT) as pdf:
        page_title(pdf)
        page_plan(pdf)
        page_zoning(pdf)
        page_interaction(pdf)
        page_modules(pdf)
        page_prefab_table(pdf)
        page_links(pdf)
        d = pdf.infodict()
        d["Title"] = "Gardens of Versailles - schema of the space"
    print("Written", OUT)


if __name__ == "__main__":
    main()
