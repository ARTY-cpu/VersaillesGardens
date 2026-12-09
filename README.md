# Château & Gardens of Versailles (Low Poly)

A navigable, interactive low poly virtual environment of the **Château and Gardens of Versailles**, built in **Unity 6** (Built-in Render Pipeline, WebGL target) from 100 % procedural C# geometry, shaders, and audio.

Start on the palace terrace, step inside the central portal to climb the **Imperial Staircase** into the **Galerie des Glaces** overlooking the gardens, then explore André Le Nôtre's grand formal parterres — from the **Parterre du Nord** (Pyramid & Crown Basins) and the **Parterre du Midi / Orangerie** (via the *Cent-Marches* stairs) to **Latona**, the walkable **Allée Royale (Tapis Vert)**, and the **Bassin d'Apollon** facing the Grand Canal.

Your mission: find all **12 fountaineers' valves** and bring the *Grandes Eaux* back to life.

| | |
|---|---|
| **Repository** | https://github.com/Arty-CPU/VersaillesGardens |
| **Interior** | Galerie Basse (ground floor), Imperial Double Staircase, **Galerie des Glaces** (72 m, 1st floor), Salons de la Guerre & de la Paix |
| **Gardens & Fountains (12)** | Parterre d'Eau (2), Latona & Lizard Basins (3), Parterre du Nord — Crown Basins & Pyramid (3), Parterre du Midi & Orangerie (3), Allée Royale & Bassin d'Apollon (1) |
| **Authors** | Arthur Magnette ([@Arty-CPU](https://github.com/Arty-CPU)), Alexandre Chauvin ([@Alexxoxx](https://github.com/Alexxoxx)), Enzo Scandolera ([@KCDoctor](https://github.com/KCDoctor)) |
| **Unity version** | Unity 6 (`6000.6.11f1+`), Built-in Render Pipeline, target **WebGL** |
| **Play (WebGL)** | https://arty-cpu.github.io/VersaillesGardens/ |
| **Master Plan (PDF)** | [`Docs/Schema_Versailles.pdf`](Docs/Schema_Versailles.pdf) |

![Aerial view](Docs/img/view_aerial.png)

## Visual & Rendering Upgrades (Built-in RP, WebGL-safe)

- **PBR Vertex-Color + Baked Vertex AO (`LowPolyFlat.shader`, `LowPolyMeshBuilder.cs`)**: UV0 encodes per-face metallic reflectance (gilded bronze, patinated bronze, wrought iron) and procedural ground/underside ambient occlusion without breaking static batching.
- **Reflective Royal Water (`LowPolyWater.shader`)**: Multi-directional ripples, Fresnel sky/ReflectionProbe mirror sheen, and subtle shimmer across all pools.
- **Palace Interior Shaders (`LowPolyMirror.shader`, `LowPolyGlass.shader`)**: 17 bevelled Venetian mirror arcades reflecting the sunlit garden windows, transparent arched glazing overlooking the Parterre d'Eau, glowing crystal chandeliers (`M_ChandelierGlow`), warm interior lighting, floating sunbeam dust motes, and `ReflectionProbes`.
- **Lightweight Post-Processing (`LowPolyPostFX.cs` / `LowPolyPostFX.shader`)**: Single-pass ACES Filmic tonemapping, subtle warm bloom, golden-hour color grading, and vignette (toggle anytime with **P**).

## Trio Scope Calibration (~120–130 person-hours: 3 × 5 h/week × 2 months)

The codebase is cleanly partitioned into three low-conflict modules matching a 3-person team:

1. **Rendering & Shaders (~28 h)**: `LowPolyFlat.shader`, `LowPolyWater.shader`, `LowPolyMirror.shader`, `LowPolyGlass.shader`, `LowPolyPostFX.shader` / `.cs`, `LowPolyMeshBuilder.cs`.
2. **Missing Gardens & Fountains (~52 h)**: `GardenExpansionKit.cs`, `GardenExpansionScene.cs` (Parterre du Nord, Parterre du Midi, Cent-Marches & Orangerie, Tapis Vert & Apollo Fountain).
3. **Palace Interior, HUD & QA (~40 h)**: `PalaceInteriorBuilder.cs` (Galerie Basse, Imperial Staircase, Galerie des Glaces, Salons Guerre & Paix), `GameUI.cs`, `SceneBuilder.cs`, `GardenPlayTests.cs`, `Docs/make_schema_pdf.py`.

## Controls

| Action | Keys |
|---|---|
| Move | W A S D, Z Q S D (AZERTY) or arrow keys |
| Look | Mouse |
| Walk faster | Hold Shift |
| Activate valve | E or left mouse click |
| Toggle Post-FX (ACES / Bloom) | P |
| Mouse sensitivity | + / - |
| Help | H (or F1) |
| Pause / release mouse | Esc (click to resume) |

## Rebuilding

From the Unity menu **Versailles**:

1. *Build prefab kit*: materials, meshes and prefabs (`KitBuilder`, `GardenExpansionKit`, `PalaceInteriorBuilder`)
2. *Build scene*: assembles the full estate (`SceneBuilder`, `GardenExpansionScene`, `PalaceInteriorBuilder`)
3. *Build kit + scene*: steps 1 and 2 together
4. *Build WebGL*: outputs to `Build/WebGL` (gzip + decompression fallback)
5. *Capture documentation images*: updates all views & orthographic floor plan in `Docs/img/`

From the command line:

```bash
unity run . -- -executeMethod Versailles.EditorTools.BuildScript.BuildAndCapture
unity test . --mode PlayMode
python3 Docs/make_schema_pdf.py
```
