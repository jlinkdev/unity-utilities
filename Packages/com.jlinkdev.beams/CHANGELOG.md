# Changelog

All notable changes to this package are documented here.

## [Unreleased]

- Replaced Energy Studies with Beam Laboratory, a switchable five-preset chamber with a brushed titanium emitter and gunmetal absorber.
- Added faster, higher emitter approaches and a focusing sleeve that shows the optical axis. The absorber keeps its orientation as it floats vertically.
- Added optional airborne scatter to Trip Laser and independently moving core, sheath and eddy layers with local flicker to Mining Plasma.
- Added pulses that travel from the emitter to the absorber along the trailing Golden Tether, independently restriking forks on Branching Lightning, and a 2.5× faster return flow on Tractor Stream.

- Added capped volume tubes, orbiting filaments, source and impact accents, thermal particles, and two importable studies.
- Added trip laser, mining plasma, golden tether, tractor, and orbital presets or prefabs.
- Connected the Shader Graph subgraphs and added the Ribbon Flow consumer graph and material.
- Fixed restrike junctions, branch taper, contact callback state, demo pulse visibility, and authoring/sample identifier collisions.

- Standardize installation, quick start, sample, requirements, and limitations documentation; preserve detailed guidance in linked manuals.
- Add the Beam Kit Demo guide and update architecture notes to describe the implemented contact APIs.

## [1.0.0-pre.1] - 2026-08-11

### Added

- Composable transform, raycast, sphere-cast, and smoothed endpoint providers with surface metadata.
- Straight and Bezier path providers plus resampling, sag, structural noise, electrical, and branch modifiers.
- Neutral contact enter/stay/exit/tick events and non-allocating caller-owned polling.
- Procedural ribbon renderer, Line Renderer adapter, renderer groups, render profiles, endpoint visuals, and pulse driver.
- Animated URP beam shader, four material presets, a Shader Graph-compatible function library, and four native beam subgraphs.
- Editor creation menus, live diagnostics, importable demo, documentation, and automated EditMode coverage.
