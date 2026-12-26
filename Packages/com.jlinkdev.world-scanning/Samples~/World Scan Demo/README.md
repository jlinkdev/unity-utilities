# World Scan Demo

Open `Scenes/World Scan Demo.unity` and enter Play mode.

The survey pole emits a cyan pulse across the grid at dawn. Follow the bright front from the ground onto the nearest slab. A fine lattice trails the front and fades as it passes. Watch the receiver strips on the first two slabs light up as the pulse reaches each one.

The sample opens with **Survey Cyan** and repeats automatically. Click the view or press **C** to show the controls. Click outside the card or press **C** again to close it.

- **Emit Pulse** or **Space** restarts the current sweep.
- **Next Profile** or **N** cycles through the spherical **Survey Cyan** and **Tactical Amber** profiles and the cylindrical **Vertical Systems Sweep**.

The camera uses the sample's Scan Camera Pass. Each profile controls the bands, trails, triplanar grid and edge accents. Enable **Fade Trail Behind Front** on a profile to confine the wake and material reveal to the distance set by **Trail Length**.

## Sample presentation

For the shared fonts, icons and sample header, install Sample Framework
from the same revision. Use **Install package from git URL** in Package Manager.

```text
https://github.com/jlinkdev/unity-utilities.git?path=/Packages/com.jlinkdev.sample-framework
```

For a local checkout, use **Install package from disk** and select
`Packages/com.jlinkdev.sample-framework/package.json`.
