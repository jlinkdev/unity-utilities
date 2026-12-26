# Changelog

## 0.1.0 - Unreleased

- Added finite rectangular water bodies with shared CPU/GPU wave parameters and
  triangle-interpolated surface queries.
- Added URP surface shading, displaced waterline boundary rendering, underwater
  absorption, fog, saturation, distortion, and procedural caustics.
- Added camera state and contact events, debug views, and point-based buoyancy.
- Added an optional suspended-particle cloud clipped to the animated finite volume.
- Added explicit renderer setup, three profile presets, and inspector guidance.
- Water Laboratory includes a realtime daylight courtyard, three buoyant equipment
  cases, and smooth camera transitions between above-water, waterline, and submerged views.
- Surface ripples vary across scales. Underwater caustics follow the main light and
  receiver shadows, and water transmission accounts for the project's color space.
- Added depth-dependent, seven-band caustics. Crossing ripples cast bright
  silver intersections with separated gold, cyan and blue shoulders on
  submerged receivers. Reflected sunlight follows the moving water surface
  and forms localized patches at different heights on opaque walls.
  Local lights add per-pixel surface highlights.
- Added an Art Directed wall-caustics mode with scene-placed patches. The
  Laboratory carries loose, pearl-edged ripples across the shaded slate panels
  and into the sunlit rear bays. The profile's Caustics Dispersion controls
  their color separation together with the submerged caustics. Select Wave Driven on the
  water body to use reflected wave lighting instead.
- Surface transmission follows the submerged viewing distance to the receiver or
  finite pool boundary. The waterline refracts scene detail near the camera and
  the surface forms a contact edge around intersecting geometry.
- Smooth water reflects nearby opaque geometry on both sides of the interface.
  Submerged reflections carry the pool's absorption and distance fog, and
  grazing views across shallow water retain the shallow tint.
- Updated the Water Laboratory with realtime pillar shadows, contact occlusion,
  teal distance haze, bloom, and directional highlights on brushed roof beams.
- Added optional depth-dependent scattering. The Laboratory's Calm profile
  uses it to soften distant caustics and preserve color on the nearest steps.
- Fixed double color conversion on the water surface in Linear projects. The
  surface and underwater composite now receive the same profile colors.
- The Laboratory Camera uses the sample renderer for ambient occlusion and
  water effects and applies its own grading. The sample registers that renderer
  as an additional choice on the active URP asset.
- Defined initial supported scope and a validation record for release readiness.
