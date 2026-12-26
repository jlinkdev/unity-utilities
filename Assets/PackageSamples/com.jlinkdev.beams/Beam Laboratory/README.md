# Beam Laboratory

Open **Scenes/Beam Laboratory.unity** in a Unity 6 project with an active URP renderer and press Play. The titanium sphere climbs, closes the distance to the absorber and brakes into a hover. Its short focusing sleeve shows where the lens is aimed throughout each pass. The gunmetal plate keeps a fixed orientation and floats a few centimetres vertically. Use the lower-left buttons or keys **1–5** to change beams in motion.

| Key | Beam | What to look for |
| --- | --- | --- |
| 1 | Trip Laser | A fine red line catches drifting haze and dust. Disable the **Air scatter** child on the Trip Laser prefab or scene instance for a clean, solid laser. |
| 2 | Mining Plasma | A white-hot core races toward the plate. The orange sheath flows more slowly, eddies move back toward the lens, and small hot spots flicker inside the column. |
| 3 | Golden Tether | Bright pulses travel from the lens to the plate along twisting golden filaments. The middle of the tether swings through each turn while both ends stay attached. |
| 4 | Branching Lightning | A sustained violet-blue channel restrikes rapidly. Its thinner forks grow from changing points on the channel and jump to new directions independently. |
| 5 | Tractor Stream | Narrow cyan rings run from the plate back to the emitter at about three rings per second. |

Each style in **Prefabs** also works independently. Move the target child to aim a prefab. The brushed metal and plasma flow use exported textures included in **Textures**.

The emitter chooses a fresh route each time you press Play. For a repeatable comparison, set **Motion Seed** on the calibration chamber to the same nonzero value before each run.

In the Unity Utilities checkout, edit the two `.proctex` recipes under `Assets/PackageDevelopment/Beams`. Choose **Tools > jlinkdev > Beams > Rebuild Beam Laboratory** to export the PNGs, rebuild the scene and publish the sample.

## Sample presentation

For the shared fonts, icons and sample header, install Sample Framework
from the same revision. Use **Install package from git URL** in Package Manager.

```text
https://github.com/jlinkdev/unity-utilities.git?path=/Packages/com.jlinkdev.sample-framework
```

For a local checkout, use **Install package from disk** and select
`Packages/com.jlinkdev.sample-framework/package.json`.
