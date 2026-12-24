# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- A documentation website (`Website~`) and a GitHub Actions workflow that publishes it.
- A warning when the Pixel Renderer Feature has no settings asset, which turns the whole pipeline
  off and leaves water invisible, and one when `PixelWaterShoreline` finds no shore mesh.

### Fixed

- Mouse wheel zoom on `PixelPerfectIsometricCamera` barely moved, because the Input System's already
  normalised scroll value was divided by 120 again. One notch now changes the size by **Zoom Speed**.
- Cameras on a renderer without the Pixel Renderer Feature were drawn at the internal resolution as
  well. The render scale now only applies to cameras whose renderer carries the feature.
- Point and spot lights lost their bands in a scene without a directional light.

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
