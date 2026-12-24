# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

## [0.2.0] - 2026-12-24

### Added

- A documentation website (`Website~`) and a GitHub Actions workflow that publishes it.
- A warning when the Pixel Renderer Feature has no settings asset, which turns the whole pipeline
  off and leaves water invisible, and one when `PixelWaterShoreline` finds no shore.
- **Tools > Pixel Pipeline > Set Up Project** and a **Setup** page in the settings window. They add the
  renderer feature, create and assign a settings asset, and set the URP options the package needs, on
  every quality level and with undo.
- New settings assets come with the cloud noise and the rain and wind streak materials assigned, and
  new components find the settings asset, controller, camera, lights, mesh, and material they need.
- The Inspector of each component lists what keeps it from working, such as a missing reference, a
  settings asset the renderer does not use, or water on the Default layer.
- `PixelWaterShoreline` finds the banks of Unity terrains.
- Missing shader references are added to the renderers when a player is built.
- The demo scene shows its controls on screen.

### Changed

- Grass, foliage, cloud shadows, outlines, the final upscale, and the camera's pixel snapping are
  rewritten, and the package's textures are new. Grass is drawn as whole tufts with one colour and
  brightness each, gusts travel across the meadow, and outlines no longer appear on sloping surfaces.
- **Breaking:** the properties of the grass, grass terrain, and foliage materials have new names.
  Copies of `MAT_Grass`, `MAT_GrassTerrain`, or `MAT_Foliage` need their colours set again.
- **Breaking:** on the Clouds page, **Clear Coverage**, **Overcast Coverage**, and **Edge Softness**
  replace **Threshold**, **Contrast**, **Power**, **Coverage Influence**, **Divergence Angle**, and
  **Shadow Minimum**.
- **Breaking:** on the Outline page, **Line Width** replaces **Kernel Radius**.
- God rays are softer and dimmer by default.

### Removed

- **Breaking:** `Tools > Pixel Pipeline > Configure Renderers` and `PixelRendererSetup`. Use **Set Up
  Project** or `PixelPipelineSetup.FixAll()`.
- **Breaking:** the outline settings **Grazing Angle Start**, **Grazing Depth Scale**, and **Crease
  Depth Low** / **High**, which are no longer needed.
- **Breaking:** the textures `Albedo2Noise`, `Albedo3Noise`, `CloudNoise2`, `WindNoise`,
  `accentleaf`, `foliage_sprite`, and `grassleaf`.

### Fixed

- Mouse wheel zoom on `PixelPerfectIsometricCamera` barely moved, because the Input System's already
  normalised scroll value was divided by 120 again. One notch now changes the size by **Zoom Speed**.
- Cameras on a renderer without the Pixel Renderer Feature were drawn at the internal resolution as
  well. The render scale now only applies to cameras whose renderer carries the feature.
- Point and spot lights lost their bands in a scene without a directional light.
- Builds had no pixel look when **Configure Renderers** had not been run.
- A second `PixelWaterPlanarReflection` could turn the first one's reflection off.
- `PixelPerfectIsometricCamera` without a follow target undid movement from other scripts.
- The weather entries and **Reset To Profile** in the environment controller's context menu could not
  be undone.

## [0.1.0] - 2026-10-05

### Added

- First release as a UPM package, `com.schyro.pixel-pipeline`, with the `PixelPipeline.Runtime`
  and `PixelPipeline.Editor` assemblies.
- The scene is drawn at the internal resolution instead of at screen resolution followed by a
  point downsample, which remains as the fallback for the scene view and camera stacks.
- Banded lighting on the deferred paths: every G-buffer pixel is lit with banded lights, pixel
  shadows, and zoned ambient, so URP Lit, Simple Lit, and Shader Graph Lit materials need no change.
- The demo scene as an importable **Demo** sample (`Samples~/Demo`), with its own settings asset,
  `PixelPipelineDemoSettings`.

### Removed

- `PixelPipeline/Lit`, `MAT_PixelLitDefault`, the automatic material conversion on model import
  and on adding objects to a scene, the **Convert Materials** commands, and the **Materials** page
  of the settings window. Materials that used `PixelPipeline/Lit` go back to URP Lit.
- The `Tools > Pixel Pipeline > Rebuild Demo Scene` command; the demo scene is now authored by hand.

### Changed

- Light bands need a **Deferred+** (or **Deferred**) renderer; forward renderers keep URP's smooth
  lighting.
- Grass, foliage, and grass terrain use `UniversalForwardOnly` and `DepthNormalsOnly` passes, which
  every rendering path draws.
- Shader includes resolve through `Packages/com.schyro.pixel-pipeline/`, so the package no longer
  depends on where it sits in a project.
- The settings asset stays in the host project and is not part of the package.
