# jlinkdev Water System

A bounded water system with animated surface shading, a refractive waterline,
underwater atmosphere, and focused sunlight on submerged surfaces and nearby
walls. Surface queries, point buoyancy and suspended particles follow the same
waves.

[Install](#installation) · [Quick start](#quick-start) · [Run the sample](#sample)

![A floating case at the waterline of the courtyard pool, with depth markers and submerged steps below](Documentation~/Images/courtyard.jpg)

## Requirements

- Unity 6 (`6000.0` or newer).
- Universal Render Pipeline `17.0.3` or compatible newer version, with **Render Graph enabled**.
- A forward Universal Renderer with **Water Renderer Feature**.
- A desktop graphics API with the render-target formats required by URP.

Water Laboratory lighting has been checked in Gamma and Linear color spaces
on Windows Direct3D 11 with Unity `6000.0.58f1` and URP `17.0.4`.
For player, image and package test results, see the [validation record](Documentation~/validation.md).

## Installation

In **Window > Package Manager**, choose **Add package from git URL** and enter:

```text
https://github.com/jlinkdev/unity-utilities.git?path=/Packages/com.jlinkdev.water-system
```

Append `#<tag-or-commit>` to pin a revision. For a local checkout, choose **Add
package from disk** and select this package's `package.json`. For an exported
`.tgz`, choose **Add package from tarball** and select the archive.

## Quick start

1. Select the **Universal Renderer Data** asset used by your camera. Choose
   **Tools > jlinkdev > Water System > Add Feature to Selected Renderer**.
2. Create a profile with **Assets > Create > jlinkdev > Water System > Calm Water
   Profile**. Coastal and Stylized presets are also available.
3. Choose **GameObject > jlinkdev > Water System > Water Body**. Assign the
   profile, set **Size**, **Depth**, and mesh **Resolution**, and position the body.
   Keep its world rotation at zero and world scale at one.
4. Add **Water Camera** to your camera for crossing events, body override, and
   debug views. The renderer works without this optional component.
5. For floating objects, add a `Rigidbody` and `WaterBuoyancy`. Set local float
   points around the hull and choose a `Body Override` when bodies overlap.

The feature requests depth and opaque color textures. Importing the core package
leaves project render settings unchanged. See the [manual](Documentation~/manual.md)
for setup, tuning, and a complete surface query example.

## Sample

For the courtyard materials, fixtures and controls, install **Sample Framework** from the
same revision before importing the scene. Use **Install package from git URL** in Package Manager.

```text
https://github.com/jlinkdev/unity-utilities.git?path=/Packages/com.jlinkdev.sample-framework
```

Import **Water Laboratory** from the package's **Samples** tab. Open
`Scenes/Water Laboratory.unity` and press Play. The camera opens at the surface
of a sunlit tiled courtyard. Choose **1 Above**, **2 Waterline**, or **3 Below**
with the buttons or number keys. One camera moves smoothly between the views as
three buoyant cases float above the depth markers and submerged steps.
The included water profiles can be assigned on the Water Body.

The Laboratory Camera selects the included Water Renderer for its ambient
occlusion and water passes. Opening the sample registers this renderer on the
host URP assets. Use the Game view to preview the camera's output.
See the [sample guide](<Samples~/Water Laboratory/README.md>).

<details>
<summary>Cross the waterline · silent loop</summary>

![The view rises above the floating cases, passes below them to the submerged steps, then returns to the waterline](Documentation~/courtyard-dive.webp)

</details>

Full-size captures from the validation record · [Above](Documentation~/Images/above-water.png) · [Waterline](Documentation~/Images/waterline.png) · [Below](Documentation~/Images/underwater.png)

## Limitations

- Initial `0.1.0` implementation. Automated tests,
  editor/player render checks, and candidate archive sample import passed on
  the recorded configuration. The validation record includes a Waterline GPU
  timing comparison. Other platforms and larger scenes remain untested.
- Horizontal, finite rectangular bodies; translation only. No rivers, arbitrary
  volume meshes, an infinite ocean, or external water-shader integration.
- One water volume is composited per camera. Multiple separated surface bodies
  can exist; overlapping and simultaneously visible volumes need an explicit
  `WaterCamera.BodyOverride` and are not blended together.
- Broad waves are vertical height fields with at most eight directional waves.
  Detail shading, foam, and caustics are visual approximations.
- Refraction and underwater depth use opaque scene color/depth. The surface
  writes depth for wave self-occlusion; transparent objects behind the interface
  need custom integration. Screen-edge refraction and reflection cameras also
  have screen-space limitations.
- Point buoyancy supplies forces to rigidbodies. It does not implement swimming,
  boat propulsion, displaced-volume fluid simulation, or a character controller.
- XR, overlay cameras, planar reflections, splash effects, and audio
  are outside this release. Hooks are provided for project-specific responses.

## Documentation

- [Manual and API](Documentation~/manual.md)
- [Design and scope](Documentation~/design.md)
- [Validation and release checklist](Documentation~/validation.md)
- [Changelog](CHANGELOG.md)

## License

MIT. See [LICENSE.md](LICENSE.md).
