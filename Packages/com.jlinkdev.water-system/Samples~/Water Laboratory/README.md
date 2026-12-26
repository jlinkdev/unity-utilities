# Water Laboratory

Open `Scenes/Water Laboratory.unity` and press **Play**. The camera starts at the
waterline in a daylight courtyard. Three floating cases cross the surface, with
five depth markers and pale submerged steps visible below them.

## Controls

Click **1 Above**, **2 Waterline**, or **3 Below** in the lower left, or press the
corresponding number key. The camera eases between positions. Selecting another
view during the move redirects it from its current position. Waterline follows
the local wave height so the same case stays visible in air and water.

## Camera rendering

Use Unity 6 with URP 17 and Render Graph enabled. Open the Game view to see the
Laboratory Camera's **Water Renderer** override. It supplies water effects and
screen-space ambient occlusion. The camera requests depth and opaque textures
and selects its grading volume for ACES tonemapping and bloom.

Opening the scene or building it registers Water Renderer as an additional choice
in the project's writable URP assets. The renderer assigned to other cameras
stays the same. If a URP asset is read-only, add the sample's Water Renderer to
the renderer list in a writable copy to enable the override. Main-light shadow
resolution, cascade count, soft-shadow support and HDR grading mode follow the
active URP asset.

## Customize

Assign the **Calm**, **Coastal**, or **Stylized** profile to `Water Body` in the
Inspector to compare their appearances. Duplicate a profile to edit its waves, tint,
foam, waterline, and caustics. Keep the body's world rotation and scale at identity.
The Calm profile uses full **Caustics Dispersion** for the gold and blue edges
on the nearest steps and the softer colored folds on the courtyard walls.
**Depth Dependent Scattering** softens the underwater glints across
the pool. Adjust **Density** to change how far into the basin they stay distinct.
Expand **Water Body > Wall Caustics** in the Hierarchy to edit the ripples
across the slate panels behind the floating cases and around the corner into
the sunlit bays. **Pattern Size** controls the spacing of the folds.
Move or rotate a patch in the Scene view, then adjust **Size**,
**Softness**, **Strength**, or **Speed** on its component. For a comparison
from the same camera, switch **Wall Caustics Mode** to **Wave Driven**.
**Reflected Caustics Strength** sets the overall wall brightness in either mode.
Looking across the pool, the surface picks up nearby opaque
geometry and falls back to the courtyard probe for distant reflections.
Inspect the floating crates' `WaterBuoyancy` components to tune local float points.
The three station transforms set camera position and aim. The Water Camera
component on Laboratory Camera provides the water mask and path length debug views.

The scene and assets are ready to use after Package Manager sample import. No
development builder or other files from the source repository's `Assets` folder
are required. Source-repository maintainers can rebuild this scene with
`WaterSystemDevelopmentBuilder.BuildAll`; it publishes the authoring assets into
the package sample and does not alter project Graphics or Quality settings.

## Sample presentation

For the courtyard stone shader, wall sconces, fonts and button styling, install Sample Framework
from the same revision. Use **Install package from git URL** in Package Manager.

```text
https://github.com/jlinkdev/unity-utilities.git?path=/Packages/com.jlinkdev.sample-framework
```

For a local checkout, use **Install package from disk** and select
`Packages/com.jlinkdev.sample-framework/package.json`.

The sun, poolside fill, sconces, and reflection probe run in realtime. The probe
captures the courtyard on startup and excludes the moving cases and water.
