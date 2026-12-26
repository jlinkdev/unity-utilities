# jlinkdev World Scanning

World-space scan pulses for URP, with surface bands, grids, geometry accents,
material reveal helpers, receiver callbacks, and Timeline integration.

[Install](#installation) · [Quick start](#quick-start) · [Run the sample](#sample)

![A Tactical Amber pulse spreads from the survey pole and climbs the nearest wall at dawn](Documentation~/Images/range-amber.jpg)

## Requirements

- Unity 6 (`6000.0` or newer).
- URP `17.0.3` or a compatible newer version, with **Render Graph enabled**.
- Timeline `1.8.7` (declared as a package dependency).

These are declared requirements, not a test matrix for every editor and platform.

## Installation

In **Window > Package Manager**, choose **Add package from git URL** and paste:

```text
https://github.com/jlinkdev/unity-utilities.git?path=/Packages/com.jlinkdev.world-scanning
```

Append `#<tag-or-commit>` to pin a revision. For a local checkout, use **Add package
from disk** and select this package's `package.json`.

## Quick start

1. Add **World Scan Renderer Feature** to the Universal Renderer Data used by your camera, or use **Tools > jlinkdev > World Scanning > Add Renderer Feature**.
2. Create a profile with **Assets > Create > jlinkdev > World Scanning > Scan Profile**.
3. Add `ScanEmitter` to a GameObject and assign the profile.
4. Call `Emit()` from gameplay, a UnityEvent, or the component inspector during Play.

For a code-driven scan, see the complete example in the API guide.

## Sample

For the shared header and controls, install **Sample Framework** from the
same revision before importing the scene. Use **Install package from git URL** in Package Manager.

```text
https://github.com/jlinkdev/unity-utilities.git?path=/Packages/com.jlinkdev.sample-framework
```

Import **World Scan Demo** from the package's **Samples** tab. Open
`Scenes/World Scan Demo.unity` and press Play. A survey pole sends a pulse across a
grid floor and a receding row of graphite walls at dawn. Press **Space** to emit again,
**N** to cycle profiles, or click the view to open the controls. The sample camera has its own Scan Camera Pass.
See the [sample guide](<Samples~/World Scan Demo/README.md>).

The first sweep uses **Survey Cyan**. Watch the ring reach the first wall, then
press **N** for the wider band of **Tactical Amber** shown above.

![A thin cyan ring crosses the grid and reaches the first wall of the survey range](Documentation~/Images/survey-range.jpg)

<details>
<summary>Follow the amber pulse · silent loop</summary>

![An amber ring spreads from the survey pole and climbs the row of walls](Documentation~/amber-sweep.webp)

</details>

## Limitations

- Initial `0.1.0` release; validate camera stacks, graphics APIs, and target hardware.
- Up to 16 concurrent pulses; overlapping scans increase per-pixel rendering cost.
- Render Graph URP only; no Compatibility Mode, Built-in, or HDRP support.
- No sonar simulation, persistent fog of war, terrain discovery data, or minimap rendering.

## Documentation

[Manual](Documentation~/manual.md) · [API](Documentation~/api.md) ·
[Performance and troubleshooting](Documentation~/performance-and-troubleshooting.md) · [Changelog](CHANGELOG.md)

## License

MIT. See [LICENSE.md](LICENSE.md).
