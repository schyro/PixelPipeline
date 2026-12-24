![Pixel Pipeline](Documentation~/Images/banner.webp)

<div align="center">

**Pixel art rendering for Unity URP. Keep your 3D scene and its materials.**

The scene is drawn at a low resolution, lit in flat steps and scaled up sharply.<br>
Weather, water, grass and foliage are included, and they all share the same pixels.

[![Unity 6000.3+](https://img.shields.io/badge/Unity-6000.3%2B-222c37?logo=unity&logoColor=white)](https://unity.com/releases/editor/archive)
![URP 17.3](https://img.shields.io/badge/URP-17.3-4c8bb5)
![Renderer: Deferred+](https://img.shields.io/badge/renderer-Deferred%2B-e39a48)
![Platform: PC](https://img.shields.io/badge/platform-PC-6f8f2f)
[![License: MIT](https://img.shields.io/badge/license-MIT-a4683a)](LICENSE)

[Website](https://schyro.github.io/PixelPipeline/) · [Features](#features) · [Install](#install) · [Setup](#setup) · [Demo](#demo) · [Technical reference](Documentation~/TechnicalReference.md)

</div>

---

![The demo scene in plain URP on the left and through Pixel Pipeline on the right](Documentation~/Images/before-after.webp)

<p align="center"><sub>The same frame in plain URP and through Pixel Pipeline, at an internal height of 270.</sub></p>

## Features

| Feature | What you get |
| :-- | :-- |
| **Pixel rendering** | Low internal resolution, sharp upscale, optional outlines |
| **Lighting** | Light in flat bands and shadows with one-pixel edges, for the sun, point and spot lights |
| **Day and night** | A sun and moon cycle with its own sky and ambient colours |
| **Weather** | Sunny, Cloudy and Rain, blending into each other |
| **Clouds and god rays** | Cloud shadows that drift over the ground, and light shafts through the gaps |
| **Water** | Depth bands, refraction, shore foam, glints, waves and planar reflection |
| **Grass and foliage** | GPU-instanced grass and leafy tree crowns that move in one shared wind |
| **Isometric camera** | An optional controller that moves in whole pixels |

URP Lit and Shader Graph materials work as they are.

<table>
  <tr>
    <td width="50%"><img src="Website~/images/water.webp" alt="A pond with depth bands, shore foam and small glints"></td>
    <td width="50%"><img src="Website~/images/rain.webp" alt="Rain landing on the pond and the jetty"></td>
  </tr>
  <tr>
    <td align="center"><b>Water</b></td>
    <td align="center"><b>Rain</b></td>
  </tr>
  <tr>
    <td width="50%"><img src="Website~/images/lights.webp" alt="Warm point lights by the pond at night"></td>
    <td width="50%"><img src="Website~/images/shafts.webp" alt="The cabin and the pond on a cloudy afternoon"></td>
  </tr>
  <tr>
    <td align="center"><b>Night lights</b></td>
    <td align="center"><b>Cloud shadows</b></td>
  </tr>
</table>

## Install

In Unity, open **Window > Package Manager**, choose **+ > Install package from git URL** and enter:

```
https://github.com/schyro/PixelPipeline.git
```

URP and the Input System are installed with it. You need Unity 6000.3 or newer; mobile is not
supported.

## Setup

1. Create a settings asset with **Assets > Create > Rendering > Pixel Pipeline Settings**.
2. Select your URP renderer asset and set **Rendering Path** to **Deferred+**.
3. Add **Pixel Renderer Feature** to the renderer and assign the settings asset to it.
4. Run **Tools > Pixel Pipeline > Configure Renderers**.

The Game view now renders as pixel art. Everything else is set in
**Tools > Pixel Pipeline > Settings Window**, with live previews and undo.

> [!IMPORTANT]
> Do not leave the settings slot of the renderer feature empty. Without a settings asset the
> pipeline is off and water is invisible.

The rest is optional. Open what you need:

<details>
<summary><b>Day, night and weather</b></summary>

1. Add `PixelEnvironmentController` to an empty GameObject. Assign the settings asset, the sun light,
   the camera and, if you have one, a moon light.
2. Open the settings window and assign these assets from the package:

   | Page | Assign |
   | :-- | :-- |
   | Clouds | `Textures/CloudNoise` |
   | Rain | `Materials/MAT_PixelRain` and `Materials/MAT_RainSplash` |
   | Wind Streaks | `Materials/MAT_WindStreaks` |

3. Add `PixelRainRenderer` and `PixelWindStreakRenderer` to the same GameObject and assign the
   controller to each.

</details>

<details>
<summary><b>Water</b></summary>

1. Create a material with the `PixelPipeline/Water` shader and put it on a flat, subdivided mesh.
2. On the URP asset, turn on **Opaque Texture** and set **Opaque Downsampling** to **None**.
3. Set the colours, foam, glints and waves on the **Water** page.

</details>

<details>
<summary><b>Grass</b></summary>

1. Give the ground a collider. Grass is placed by casting rays down onto it.
2. Add `GrassSpawner` to an empty GameObject. Assign Unity's built-in **Quad** to **Grass Mesh** and
   `MAT_Grass` to **Grass Material**.
3. Set **Terrain Layer** to the ground's layer and size **Spawn Area** so that the box contains the
   ground, in height too.
4. Set **Grass Count** and the blade size under **Scale**, then press Play.

Grass is generated at runtime. After changing placement values while playing, choose
**Regenerate Grass** from the component's context menu. Put `MAT_GrassTerrain` on the ground to match
its colours to the grass.

</details>

<details>
<summary><b>Tree foliage</b></summary>

1. Create an empty GameObject where the crown should be and add `PixelFoliageCanopy`.
2. Assign `MAT_Foliage` to its MeshRenderer and scale the GameObject to size the crown.
3. Set **Card Count** and **Card Size** for how dense and how large the leaves are.
4. For your own crown shape, assign a closed mesh with Read/Write enabled to **Canopy Shape**.

</details>

> [!TIP]
> Materials inside an installed package are read-only. To change grass or leaf colours, duplicate
> `MAT_Grass` or `MAT_Foliage` into your `Assets` folder and use the copy.

## Demo

In the Package Manager, select **Pixel Pipeline**, open **Samples** and import **Demo**. Assign
`PixelPipelineDemoSettings` to the renderer feature, open `PixelPipelineDemo` and press Play.

| Input | Action |
| :-- | :-- |
| <kbd>1</kbd> <kbd>2</kbd> <kbd>3</kbd> | Sunny, Cloudy, Rain |
| <kbd>T</kbd> | Pause or resume the clock |
| Right mouse drag | Orbit |
| Mouse wheel | Zoom |

## Learn more

- [Website](https://schyro.github.io/PixelPipeline/): guides, moving examples and troubleshooting
- [Technical reference](Documentation~/TechnicalReference.md): every setting, how each system works, and its limits
- [Changelog](CHANGELOG.md)
- [Report a problem](https://github.com/schyro/PixelPipeline/issues)

Released under the [MIT license](LICENSE).
