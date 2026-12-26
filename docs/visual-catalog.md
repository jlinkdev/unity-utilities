# Refresh the visual catalog

Use the [catalog](../README.md) to browse the packages. Each preview links to its guide.
The first static image in that guide is the source for the catalog. Both pages link to
one file under the package’s `Documentation~` directory.

## Capture a change

1. Compare changes to the sample scenes, controls, materials and shared shaders
   with the inventory below. Use the same revision for the sample and its guide.
   Import the registered sample in Package Manager or open the
   matching scene under `Assets/PackageSamples/<package-id>/<sample>/Scenes`.
   Follow the guide for camera and renderer setup. For the shared captions, controls
   and environments, install Sample Framework from the same checkout.
2. Press Play and reproduce the state described below. Use the Game view or a
   standalone player. Let lighting and effects settle. Capture the game output at
   1600 × 900 or 1920 × 1080 before resizing. Preserve authored framing for studies
   with a different aspect ratio. Keep the original materials, controls and lighting.
   Check for clipped labels, editor chrome, personal paths and unrelated assets.
3. Compare the old and new frames side by side. For the lead image, use a clear
   16:9 view with one main subject. Crop empty space if it helps. Save a JPEG
   around quality 88–92 for shaded scenes or a PNG for fine lines and text.
   Aim for 960–1280 pixels wide and under 200 KiB. Keep smaller crops at native size.
4. Show a different state in **Sample**. When timing matters, record a short,
   silent sequence of real frames. Aim for 2–5 seconds, 12–15 fps, 480–720 pixels
   wide and under 1 MiB as animated WebP. Put the loop inside a closed
   `<details>` with a descriptive `<summary>` and blank lines around the Markdown
   image. Keep a static view above it. Leave raw frames and project files outside
   the package.
5. Check references before replacing a file, especially in historical validation
   records. Update both READMEs, the inventory entry and the alt text together.
   Use relative paths with exact case. Keep the package guide self-contained.
   In the root table, link the picture and title to the guide, the Unity version
   to `#requirements` and **Install** to `#installation`. Check the sample files,
   required assets and captures together in a clean checkout before publishing.

## Check before review

Run these checks from the repository root with Python 3.9 or later and Git.
The catalog check uses the Git index to catch omitted files, so run it after
adding the intended documentation files to the review branch.

```text
python scripts/validate-packages.py
python scripts/validate-catalog.py
git diff --cached --check
git diff --cached --stat
```

The [catalog check](../scripts/validate-catalog.py) compares the manifest list,
previews, links, alt text and inventory. It flags exact duplicate media of at
least 256 KiB, files over 5 MiB and a total above 3 MiB for root images.
It cannot judge image quality or verify that a capture matches a scene.

Render the Markdown with GitHub Flavored Markdown in light and dark themes.
Check the grid at desktop width and at 320–390 pixels. Open the image, title,
version and install links. Expand each loop, check the first and last frames
and confirm the description matches the visible behavior. Compare all previews
as thumbnails to spot stale interfaces, poor crops and repeated images.

## Capture inventory

Each entry names the registered sample and its lead file, followed by the
controls or views to reproduce and the other embedded examples. Paths start
under `Documentation~`. The current refresh used Unity `6000.3.21f1`, URP
`17.3.0` and a Windows Direct3D 11 player in linear color space. Retained
comparisons and validation captures keep their original settings. See each
package’s requirements for supported configurations.

### Effects and environments

- [Beams](../Packages/com.jlinkdev.beams/README.md) · **Beam Laboratory** · `mining-plasma.jpg`<br>
  Select Mining Plasma with **2**. Record keys **1–5** in order for `beam-laboratory-motion.mp4`. Keep about a second of each preset at normal speed for `beam-presets.webp`. Compare all five in `beam-laboratory.jpg`.<br>
  In **Orbital Descent**, wait for the column to reach the basin center for `orbital-descent.jpg` and `orbital-descent.webp`.

- [Forcefields](../Packages/com.jlinkdev.forcefields/README.md) · **Forcefield Showcase** · `preset-gallery.jpg`<br>
  Leave automatic impacts on. Frame all five shields, then switch to the 20-field stress wall.<br>
  `impact.webp` · `stress-wall.jpg`

- [Volumetric Fog and Rain](../Packages/com.jlinkdev.volumetric-fog-and-rain/README.md) · **Rain Laboratory** · `rain-laboratory.jpg`<br>
  Press **1** for the courtyard. Keep the rain streaks and lamp reflections in view. Press **2** for the shelter. Use the shared Courtyard Stone shader in Fog Laboratory and capture the first walk in Mist Sanctuary.<br>
  `rain-shelter.jpg` · `fog-laboratory.jpg` · `mist-sanctuary.jpg` · `mist-wake.webp`

- [Water System](../Packages/com.jlinkdev.water-system/README.md) · **Water Laboratory** · `Images/courtyard.jpg`<br>
  Begin at Waterline with the nearest case crossing the surface. Select **Above**, **Below** and **Waterline** for `courtyard-dive.webp`. Let each move finish.<br>
  Keep the three full-size views under `Images/` in sync with the package’s `validation.md` record.

- [Procedural Nebulae](../Packages/com.jlinkdev.procedural-nebulae/README.md) · **Starlit Passage** · `starlit-passage.png`<br>
  Use the opening flight view. Capture one eight-second slide in **Tidal Veil** at 1:1. Compare **Shoulders and Pockets** with **Shoulder Surface Detail** at the same camera position.<br>
  `tidal-veil.webp` · `shoulder-surface-detail.jpg`

- [World Scanning](../Packages/com.jlinkdev.world-scanning/README.md) · **World Scan Demo** · `Images/range-amber.jpg`<br>
  Capture Survey Cyan as it reaches the first wall for `Images/survey-range.jpg`. Press **N** for Tactical Amber. Keep the controls closed and record the sweep for `amber-sweep.webp`.

### Procedural assets

- [Procedural Books](../Packages/com.jlinkdev.procedural-books/README.md) · **Book Workshop** · `workshop.jpg`<br>
  Start with Atlas Nocturna closed. Open the cover, then turn from the illustrated spread to the journal.<br>
  `atlas-spread.jpg` · `page-turn.webp`

- [Procedural Picture Frames](../Packages/com.jlinkdev.procedural-frames/README.md) · **Frame Workshop** · `workshop.png`<br>
  Open the Ornament study in Frame. Switch to Loops and select Beads. The close-ups compare changes to Size and Gap.<br>
  `loop-detail.jpg` · `ornament-variations.png`

- [Procedural Plants](../Packages/com.jlinkdev.procedural-plants/README.md) · **Plant Studio** · `plant-studio.jpg`<br>
  Start with the shelf pothos. In Windowsill, use Grow and Grow +6 to compare stages of a jade shoot.<br>
  `pothos-variations.png` · `windowsill-jade.png`

- [Procedural Pots](../Packages/com.jlinkdev.procedural-pots/README.md) · **Pottery Workshop** · `workshop.png`<br>
  Choose Urn, then UVs and Numbered checker. Keep the vessel and turntable in frame.<br>
  `numbered-checker.jpg`

- [Procedural Meshes](../Packages/com.jlinkdev.procedural-meshes/README.md) · **Shape Studies** · `solids.png`<br>
  Open Solids and Surfaces. Keep both rows of labels in view. The linked gallery shows baked asset icons.<br>
  `surfaces.png`

- [Procedural Textures](../Packages/com.jlinkdev.procedural-textures/README.md) · **Texture Atlas** · `processing.png`<br>
  Open **Processing**, then **Gradients and LUTs**. Preserve the swatch labels and the lookup strip.<br>
  `gradients.jpg`

### Motion and interaction

- [IK](../Packages/com.jlinkdev.ik/README.md) · **IK** · `two-bone.jpg`<br>
  Open IK Demo. Frame the Two Bone IK station, move the target in the upper half of the pad, then select FABRIK Chain.<br>
  `target-pad.webp` · `fabrik.jpg`

- [Procedural Eyes](../Packages/com.jlinkdev.procedural-eyes/README.md) · **Eye Workshop** · `cat.jpg`<br>
  Choose Cat. For the tracking example choose Human and leave Auto roam enabled.<br>
  `workshop.png` · `shared-gaze.webp`

- [Portals](../Packages/com.jlinkdev.portals/README.md) · **Portal Playground** · `portal-crossing.jpg`<br>
  Walk left around the table and approach the 1:1 pair at an angle. Wait for the orange crate, then face the Size Lab entrance.<br>
  `portal-crossing.webp` · `walk-through.webp` · `size-lab.jpg`

- [Object Highlighting](../Packages/com.jlinkdev.object-highlighting/README.md) · **Selection Gallery** · `selection-states.jpg`<br>
  Leave the pointer still for the starting states. Click the coupling for the second view.<br>
  `coupling.jpg`

### Drawing and presentation

- [Blueprint Rendering](../Packages/com.jlinkdev.blueprint-rendering/README.md) · **Planetary Gearbox** · `planetary-gearbox.png`<br>
  Keep four layers. Move Explode from assembled to fully separated and back.<br>
  `gearbox.png` · `exploded-view.webp`

- [Sample Framework](../Packages/com.jlinkdev.sample-framework/README.md) · **Caption Preview** · `caption-preview.png`<br>
  Crop to the header and caption. The controls example is the Nursery preset in Pottery Workshop with the framework installed.<br>
  `workshop-controls.jpg`
