# GPR-UN-VRG-13 — Le rendu dans Unity

Companion for the session *Le rendu dans Unity — bases et bonnes pratiques* (SAE Institute
Geneva, GP-925).

Five small scenes, one per chapter of the deck. None of them is a game: each one stages one
URP asset or component, with a panel that writes the very fields the Inspector shows.
Nothing to code to go through them.

| | Unity 6.6 (6000.6) · URP 17.6 · 3D |
|---|---|
| Editor | `ProjectSettings/ProjectVersion.txt` pins `6000.6.4f1`; any 6000.6 patch opens it |
| Branch | **one**, `main`. A chapter is a folder of scenes and a namespace |
| UI | IMGUI (`OnGUI`), on purpose: the demo is about rendering, not about the interface |
| Rebuild everything | menu *Companion › Rebuild the demo scenes* |

Clone it, then add the folder in the Unity Hub (*Add › Add project from disk*).

```bash
git clone https://github.com/StudioAlbert/GPR_UN_VRG_13_RenduURP.git
```

## First opening

Everything is in the repository: the URP Asset (Forward+, GPU Resident Drawer, Adaptive
Probe Volumes), the Renderer with SSAO, the materials, the Volume profiles, one Lighting
Settings asset per scene and the five scenes. They are all written by
`Assets/Editor/CompanionSetup.cs`: if anything looks off, run
*Companion › Rebuild the demo scenes*, which rewrites them from scratch.

Keep the Inspector of `Assets/08 - Settings/URP-Asset` and *Window › Rendering › Lighting*
open next to the Game view: every chapter is read through them.

## Five chapters, one project

| Scene | Namespace | What it shows |
|---|---|---|
| `01 - Eclairage/01 - Trois lumieres` | `Chapter1Lighting` | key, fill and rim lights, ambient, SSAO as a Renderer Feature |
| `02 - URP Asset/02 - Reglages` | `Chapter2UrpAsset` | the URP Asset field by field: Render Scale, MSAA, HDR, shadow distance, cascades, resolution, GPU Resident Drawer |
| `03 - Volumes/03 - Grotte` | `Chapter3Volumes` | a global Volume, a local one with a blend distance, the blended exposure read live; tonemapping None / Neutral / ACES |
| `04 - Bake et sondes/04 - Salle cuite` | `Chapter4Baked` | Mixed sun, Baked lamps, static room, Adaptive Probe Volume, a baked reflection probe, a dynamic sphere and a metal one |
| `05 - Temps reel/05 - Salle temps reel` | `Chapter5Realtime` | the same room with nothing baked: day/night cycle, lamps that switch off, what lamp shadows cost |

The scripts of a chapter live in `Assets/03 - Scripts/<chapter>/`; `Shared/` holds the panel
every scene uses.

### 04 — bake it yourself

The baked room is **not baked** in the repository, on purpose: *Window › Rendering ›
Lighting › Generate Lighting* is the demo. Then try to switch the Baked lamps off from the
panel — nothing changes, they live in the lightmap — and turn the Mixed sun: the direct light
follows, the red bounce on the floor stays where it was baked.

## Settings worth knowing

- The GPU Resident Drawer only works with the **Forward+** (or Deferred+) path, materials
  compatible with the SRP Batcher, and no `MaterialPropertyBlock`.
- The URP Asset panel (scene 02) and the SSAO toggle (scene 01) change **assets** at runtime
  and restore them when Play stops.
- For a **build**, set *Project Settings › Graphics › BatchRendererGroup Variants* to
  *Keep All*, or the GPU Resident Drawer variants are stripped.
