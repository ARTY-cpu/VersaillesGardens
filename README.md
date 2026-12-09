# Gardens of Versailles: Parterre d'Eau & Latona (low poly)

A navigable, interactive low poly model of the entrance to the **Gardens of Versailles** along the main axis.
The visit starts on the palace terrace, goes through the two mirror pools of the **Parterre d'Eau**, then down the
**Latona stairs** (6 m drop) to the **Latona Fountain** and the two **Lizard Basins**. The Royal Walk, the Apollo
Fountain and the Grand Canal can be seen beyond a closed gate as a non-walkable vista.

Your mission is to bring the *Grandes Eaux* back to life by finding the five fountaineers' valves and opening them.

| | |
|---|---|
| **Repository** | https://github.com/Arty-CPU/VersaillesGardens |
| **Space** | Gardens of Versailles: Parterre d'Eau, Degrés de Latone, Bassin de Latone, Parterre de Latone |
| **Authors** | Arthur Magnette ([@Arty-CPU](https://github.com/Arty-CPU)), Alexandre Chauvin ([@Alexxoxx](https://github.com/Alexxoxx)), Enzo Scandolera ([@KCDoctor](https://github.com/KCDoctor)) |
| **Unity version** | Unity 6 (**6000.6.11f1**), Built-in Render Pipeline, target **WebGL** |
| **Play (WebGL)** | https://arty-cpu.github.io/VersaillesGardens/ |
| **Schema (PDF)** | [`Docs/Schema_Versailles.pdf`](Docs/Schema_Versailles.pdf) |

![Aerial view](Docs/img/view_aerial.png)

## Locomotion: continuous first-person walking

The visitor walks in first person (WASD/ZQSD + mouse, **Shift** to walk faster). The space is an open, flat,
symmetrical garden of about 120 m × 250 m that is meant to be strolled through. Walking at human speed (4.5 m/s,
9 m/s with Shift) conveys the monumental scale of the axis, and the whole axis can be covered in about a minute.
For comfort on a desktop screen we use smoothed acceleration, no head-bob and a 70° field of view. The stairs have an
invisible ramp collider so the camera glides down instead of bumping step by step. Orientation is supported by the
minimap and the area name.

## Interaction verb: ACTIVATE

Louis XIV's fountaineers opened the valves only as the King approached. Each fountain has a stone **valve ("regard")**
with a gilded hand-wheel and a floating gold marker. To activate it, aim the central reticle at it from up to 4 m and
press **E** or **left click**. The wheel turns with a ratchet sound and the jets rise progressively (faceted columns +
low poly droplets) while a 3D water sound fades in. The marker disappears, the minimap icon turns from orange to blue
and a message confirms it (for example "Latona Fountain is running (3/5)"). Activating the valve again closes it.
When all five fountains are running, a final chime and message are played.

## Interface

| Element | Information it gives |
|---|---|
| **Area panel** (top-left) | *Where am I?* Name of the current area (5 zones) with a short historical description, plus the level (terrace / stairs / lower level) and the altitude. It flashes when you enter a new area. |
| **Minimap** (top-right) | *Where am I?* Live top-down view centred on the visitor, oriented towards the west (palace at the bottom, Grand Canal at the top), with a gold arrow for the visitor's heading and orange/blue icons for dry/running fountains. Shows the X/Z coordinates in metres and the walking mode. |
| **Reticle** (centre) | *What can I do?* A small dot that becomes a gold ring when an object can be activated. The object also glows. |
| **Action prompt** (bottom-centre) | *What can I do?* Shows the key and the action ("[E] or Click: Open the valve"), the name of the object and its state (dry / running). |
| **Objective list** (bottom-left) | Progress of the mission (x / 5) and the list of fountains, coloured by state. |
| **Messages** (top-centre) | Feedback after each action. |
| **Help panel** (H) and **start/pause screen** (Esc) | Controls, story and how to read the interface. |

## Controls

| Action | Keys |
|---|---|
| Move | W A S D, Z Q S D (AZERTY) or arrow keys |
| Look | Mouse |
| Walk faster | Hold Shift |
| Activate (valve) | E or left mouse click |
| Mouse sensitivity | + / - |
| Help | H (or F1) |
| Pause / release the mouse | Esc (click to resume) |

## Project structure

```
Assets/
  Art/Shaders/      LowPolyFlat.shader, LowPolyWater.shader   (flat-shaded vertex-colour shaders)
  Art/Materials/    generated materials
  Art/Meshes/       generated low poly meshes (.asset)
  Prefabs/Kit/      structural modules: floors, walls, balustrades, hedges, gates, stairs, pools, façade bays
  Prefabs/Props/    yews, trees, orange trees, statues, vases, benches, vista
  Prefabs/Interactive/ valve, fountains, jets
  Prefabs/Player.prefab
  Scenes/VersaillesGardens.unity
  Scripts/Runtime/  locomotion, interaction, fountains, HUD, minimap, procedural audio
  Scripts/Editor/   KitBuilder (prefab kit), SceneBuilder (scene from the plan), BuildScript, ScreenshotTool
Docs/               schema PDF, its generator script, documentation images
```

Base module: **2 m × 2 m** (floors in 10 m × 10 m tiles). Scale: **1 Unity unit = 1 m**.

### Rebuilding

Everything can be regenerated from the menu **Versailles**:

1. *Build prefab kit*: materials, meshes and prefabs
2. *Build scene*: places the prefabs according to the plan
3. *Build kit + scene*: steps 1 and 2 together
4. *Build WebGL*: outputs to `Build/WebGL` (gzip + decompression fallback, so it works on GitHub/GitLab Pages)
5. *Capture documentation images*: screenshots and the top view used by the PDF

From the command line:

```
Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod Versailles.EditorTools.BuildScript.CI
python Docs/make_schema_pdf.py "<build url>" "<repo url>"
```

### Publishing on GitHub Pages

The `Build/` folder is not versioned (as required). The WebGL build is published from a separate `gh-pages` branch
that only contains the content of `Build/WebGL` (Settings > Pages > Branch: `gh-pages`, folder `/`).

## Credits and licences

- **3D models, materials, shaders, textures:** none from third parties. All meshes are generated by our own editor
  scripts (`LowPolyMeshBuilder.cs`, `KitBuilder.cs`), and the two shaders are our own.
- **Sounds:** none from third parties. The water, valve ratchet and chime sounds are synthesised at runtime
  (`ProceduralAudio.cs`).
- **Unity built-in resources:** the `LegacyRuntime` font, the `Skybox/Procedural` shader and the official
  `com.unity.ugui` package (Unity Companion License).
- **Reference plans** used for the layout: plan of the main part of the park below the palace (Wikimedia Commons) and
  the official visitor map of the Château de Versailles (2026). The model is simplified and is not a survey.

## Use of generative AI

We used **Claude (Anthropic), through Claude Code**, as a programming assistant to help write the C# scripts
(procedural low poly mesh generation, prefab kit and scene builder, locomotion, interaction, HUD, procedural audio),
the shaders, the Python script that generates the schema PDF and a first draft of this README. The group reviewed,
tested and adapted the result.
