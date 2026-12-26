# jlinkdev Procedural Eyes

Build a matched pair of human eyes, a cuttlefish with a changing pupil silhouette, or a faceted compound eye. One controller aims the group from its center. A pair mounted in parallel stays aligned even as the target passes between the eyes.

[Install](#installation) · [Quick start](#quick-start) · [Run the sample](#sample)

![Two green cat eyes with slit pupils follow the amber target in Eye Workshop](Documentation~/cat.jpg)

## Requirements

Unity 6000.0 or newer with the Universal Render Pipeline active. Eye Workshop uses UI Toolkit. The shared Sample Framework supplies the workshop controls and visual style.

## Installation

In Package Manager choose **Install package from disk** and select this package's `package.json`. The Unity Utilities checkout already embeds it. For a Git revision containing the package, use the package subfolder URL.

```text
https://github.com/jlinkdev/unity-utilities.git?path=/Packages/com.jlinkdev.procedural-eyes
```

## Quick start

1. Choose **Assets → Create → JLink → Procedural Eyes → Eye Design**. Select a starting preset in its Inspector and click **Use preset**.
2. Add **Procedural Eye** to each eye pivot and assign the design. Orient local +Z toward the resting gaze direction. Give each eye a different **Eye Index** for distinct iris or facet markings.
3. Add **Eye Controller** to the group root. Assign the eyes and a target Transform, then enter Play mode. Move the target from side to side to see both eyes turn together. Choose **Brightness** for a pupil response driven by a brightness value you supply, or **Manual** to set dilation directly.

## Sample

Import **Eye Workshop** from the package's Samples tab. Install **jlinkdev Sample Framework** when prompted, open **Scenes/Eye Workshop.unity**, and press Play. In this checkout, open the editable scene under `Assets/PackageSamples/com.jlinkdev.procedural-eyes/Eye Workshop`. [Workshop guide](<Samples~/Eye Workshop/README.md>)

Switch from **Cat** to **Human** with **Auto roam** enabled. The pair follows the same moving bead.

![Two human eyes turn toward the moving amber bead above the right iris](Documentation~/workshop.png)

<details>
<summary>Follow the roaming target · silent loop</summary>

![The human eyes move together as the bead travels across the preview](Documentation~/shared-gaze.webp)

</details>

[Eight pairs of hazel eyes](Documentation~/human-hazel-pairs.jpg) · [Six iris colors](Documentation~/human-eye-colors.jpg) · [One iris at three pupil sizes](Documentation~/human-iris.jpg)

## Limitations

The eye pivots belong to the character rig. Eyelids, surrounding skin and blinking are outside the eye model. In Brightness mode, game code supplies the light level. The Dragonfly preset has a view-dependent pseudopupil and no dilating aperture.

## Documentation

[Designs and runtime controls](Documentation~/manual.md) · [Changelog](CHANGELOG.md)

## License

[MIT License](LICENSE.md)
