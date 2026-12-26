# jlinkdev Beams

A composable beam kit with endpoints, curved and branching paths, animated URP
materials, and physics contact events. Gameplay behavior stays in your project.

[Install](#installation) · [Quick start](#quick-start) · [Run the samples](#sample)

![An orange Mining Plasma beam connects a hovering emitter to a metal plate in Beam Laboratory](Documentation~/mining-plasma.jpg)

## Requirements

- Unity 6 (`6000.0` or newer).
- URP `17.0.3` or a compatible newer version; the included materials use URP.
- Unity Physics module (installed as a package dependency).
- Unity UI Toolkit module for the Beam Laboratory selector (installed as a package dependency).
- The animated samples also use Unity's built-in Animation module; the orbital sample uses Particle System.

These are declared requirements, not a test matrix for every editor and platform.

## Installation

In **Window > Package Manager**, choose **Add package from git URL** and paste:

```text
https://github.com/jlinkdev/unity-utilities.git?path=/Packages/com.jlinkdev.beams
```

Append `#<tag-or-commit>` to pin a revision. For a local checkout, use **Add package
from disk** and select this package's `package.json`.

## Quick start

1. Use an active URP pipeline, then choose **GameObject > jlinkdev > Beams > Continuous Beam**.
2. Move the generated `Beam Target` child to set the endpoint.
3. Add or reorder path modifiers on `Beam` to change its shape.
4. Assign a material from `Runtime/Materials`, or author one using the shader contract.

Subscribe to `BeamPhysicsContacts` events when your game needs contact responses.

## Sample

For the shared header and controls, install **Sample Framework** from the
same revision before importing the scene. Use **Install package from git URL** in Package Manager.

```text
https://github.com/jlinkdev/unity-utilities.git?path=/Packages/com.jlinkdev.sample-framework
```

Import **Beam Laboratory** from the package's **Samples** tab. Open
`Scenes/Beam Laboratory.unity` and press Play. Use the buttons or keys **1–5** to switch
the hovering emitter between Trip Laser, Mining Plasma, Golden Tether, Branching Lightning
and Tractor Stream. The focusing sleeve stays aimed at the plate as the sphere climbs and closes in.
Watch the golden pulses travel toward the plate and the cyan tractor rings return toward the lens.
Each beam has a reusable prefab. [Beam Laboratory guide](<Samples~/Beam Laboratory/README.md>)

<details>
<summary>Compare all five presets · silent loop</summary>

![A moving emitter cycles through Trip Laser, Mining Plasma, Golden Tether, Branching Lightning and Tractor Stream](Documentation~/beam-presets.webp)

[Full demonstration · silent MP4, 20 seconds, 4 MiB](Documentation~/beam-laboratory-motion.mp4)

</details>

![Tractor Stream above four views of the other Beam Laboratory presets](Documentation~/beam-laboratory.jpg)

**Beam Kit Demo** demonstrates moving endpoints, automatic pulses and physics contact reporting.
[Beam Kit Demo guide](<Samples~/Beam Kit Demo/README.md>)

Import [**Orbital Descent**](<Samples~/Orbital Descent/README.md>) for a sweeping column over a basalt basin. The prefab combines three tube layers, a raycast endpoint, surface glow, a cooling trail, sparks, and a drifting thermal plume. Its scene camera has a local URP bloom volume.

<details>
<summary>Watch the orbital sweep · silent loop</summary>

![The bright contact point moves across the rock, leaving a cooling trail behind it](Documentation~/orbital-descent.webp)

</details>

[Orbital impact](Documentation~/orbital-descent.jpg) · [Compare ribbon and lightning paths](Documentation~/ribbon-studies.png)

On a Beam Ribbon Renderer, enable **Volume Tube** for a capped cross-section with view-dependent optical thickness. Leave it off for a camera-facing ribbon. **Ribbon Flow** is an editable ribbon material and Shader Graph using all four beam subgraphs.

## Limitations

- Release candidate (`1.0.0-pre.1`); validate the target project before shipping.
- Contacts follow CPU paths, not visual shader displacement.
- Branch count, segment count, and physics query frequency affect cost.
- Damage, health, forces, teams, and resource transfer are outside the package.

## Documentation

[Manual](Documentation~/manual.md) · [API](Documentation~/api.md) ·
[Architecture](Documentation~/architecture.md) · [Shader contract](Documentation~/shader-contract.md) ·
[Performance and troubleshooting](Documentation~/performance-and-troubleshooting.md) · [Changelog](CHANGELOG.md)

## License

MIT. See [LICENSE.md](LICENSE.md).
