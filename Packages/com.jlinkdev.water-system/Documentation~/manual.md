# Water System manual

## Setup and ownership

Add `WaterRendererFeature` to the Universal Renderer Data used by the base camera.
Enable Render Graph in the URP settings. The setup menu adds the feature to the
selected renderer asset and supports Undo. If the renderer already has the
feature, the menu selects it.

The Water Laboratory supplies a renderer for its own camera. Opening the sample
registers **Water Renderer** as an additional renderer on the project's default
and quality-level URP assets. The Laboratory Camera selects it for ambient
occlusion and water effects and applies its own grading. The camera's 27 m far
clip bounds its shadow distance. The active URP asset supplies the shadow atlas
resolution, cascade count and soft shadow support.

`WaterBody` creates an owned transient grid and surface material. Its profile is
a shareable asset; assigning the same profile to several bodies shares settings.
Changing a profile changes all bodies that use it. The surface's base elevation
is `transform.position.y`. Size is the X/Z extent; depth extends downward from
that elevation. World rotation and lossy scale must remain identity. Use an
untransformed parent or keep the body at the scene root.

The package's shaders live in Resources so player builds retain them. Do not
replace the generated material or mesh to customize appearance; edit the profile.
The body releases its transient resources and restores earlier mesh/material
references when disabled.

## Waves and mesh resolution

A profile accepts up to eight directional waves. Each wave has:

| Setting | Unit / meaning |
| --- | --- |
| Direction | Angle in degrees in the horizontal plane |
| Amplitude | Vertical displacement in metres |
| Wavelength | Horizontal wavelength in metres |
| Speed | Propagation speed in metres per second |
| Phase | Phase offset in radians |

The GPU displaces mesh vertices from the same packed parameters used by CPU
queries. CPU samples interpolate the actual grid triangle, so camera state and
buoyancy follow the tessellated geometry, including coarse grids. Resolution
defines the number of cells along each axis; `(resolution + 1)^2` vertices and
`2 * resolution^2` triangles are created. Start around 64–128 for a small body
and inspect the shortest waves at grazing angles. More cells improve the silhouette
at the cost of mesh memory and the surface/boundary rendering passes.

Detail normals add short crossing ripples to reflections and refraction. Fine
ripples fade at grazing angles as their projected size approaches a pixel.
Geometry and buoyancy continue to follow the profile's directional waves.

Caustics project focused sunlight onto submerged opaque surfaces. The water
samples a reusable light pattern at three depths. Crossing ripples produce
fine filaments, soft edges and bright intersections. **Caustics Strength**,
**Scale**, and **Speed** set the intensity, pattern frequency and motion.
**Caustics Dispersion** fades from a neutral single-wavelength focus at zero
to a seven-band spectrum at one. The long and short wavelengths focus on
opposite sides of a fold, producing soft gold, cyan and blue edges. The
brightest silver glints form where several wavelengths meet. Sunlight loses
color along the underwater path to the receiver and again on its way to the
camera. The receiver's color, orientation and the main light's shadows control
the visibility of the pattern.

The texture stores where different wavelengths concentrate. The shader compares
those channels and blends the resulting colors with the neutral focus according
to **Caustics Dispersion**. It uses opaque scene depth to locate the receiver
in world space, both when looking through the surface and in the underwater
camera pass. This keeps the pattern attached to the pool as the camera moves.

## Wall caustics

Choose **Wall Caustics Mode** on the water body. Both modes draw onto opaque
meshes on the profile's **Reflected Caustics Layers**. Use **Reflected Caustics
Strength** on the profile for the overall brightness. Zero skips the wall pass.

**Art Directed** gives a scene artist control over the lit areas. Select the
water body, use **Add Wall Caustic Patch**, then place the patch's center on
the wall. Aim its blue local Z axis out of the wall toward the pool and rotate
its red local X axis along the desired sweep of the folds. Adjust the width
and height of **Size** to frame the light and use a shallow depth
to keep it off nearby geometry. **Softness** feathers the boundary. **Pattern
Size** changes the spacing of the light inside it. **Strength**, **Speed** and
**Phase** let each patch have its own brightness and motion. The body uses up
to eight active patches from its list. The profile's **Caustics Dispersion**
separates warm and cool edges on the narrow folds, using the same colors as
the submerged caustics. Overlapping wavelengths form bright, pearly crossings.
Set dispersion to zero for neutral folds.

**Wave Driven** is the default for new and existing water bodies. Set the
profile's fade height in metres above the water. Follow the main light's reflection
direction from a sunlit patch of water to find a receiving wall. If a ledge
separates the wall from the pool, increase the fade height to reach the panels
above it. The slope of each patch of water aims its reflected sunlight, and
its curvature spreads or concentrates the light. As waves pass, the bright
areas move across wall panels and change height. Shorter ripples add fine
crossings inside those areas. A shadow on the water dims the light it sends
to the wall. The reflected light takes the sun's color and retains the wall's
material detail.
The search covers the water near the reflection predicted by a flat surface.
With a sun close to the horizon, a steep wave can send light onto a wall from
beyond that search area and the patch may be missed.
The receiver pass uses the mesh's original vertex positions. Custom vertex
displacement on a receiver can cause gaps.

## Surface and underwater controls

Opaque color/depth is copied before transparent rendering. The surface then
writes hardware depth so near waves occlude farther waves regardless of triangle
draw order. Later transparent geometry behind the interface is depth-occluded
and is absent from the opaque refraction source; it needs custom integration to
appear through the water. Transparent geometry on the camera's side of the
interface can still render normally.

Shallow/deep colors, absorption, refraction, smoothness, foam width/strength,
and detail-normal strength control the surface. Depth-dependent effects use
the opaque scene depth texture. Place submerged opaque geometry below the water
to make depth tint, shoreline intersection foam, and caustics visible. Looking
through the surface, absorption follows the distance to the visible submerged
receiver and ends at the finite water boundary. Vertical water depth controls
the shallow/deep tint. A long grazing ray across a shallow pool can therefore
pick up the pool's color without taking on the tint of a deep basin.

Smooth ripples reflect nearby opaque geometry from the camera's color and depth
textures. The reflection blends into the environment probe at screen edges,
at uncertain depth intersections and with increasing distance or roughness.
Offscreen and transparent objects depend on the probe for their reflection.
From below, grazing ripples can reflect the pool interior. Absorption and fog
along that reflected path give the underside the color of the surrounding water.
Nearby point and spot lights also produce highlights on the ripples.

Underwater absorption uses RGB coefficients per metre. Larger red absorption
removes red light faster. Density blends distant submerged geometry toward
Fog Color. Enable **Depth Dependent Scattering** for a murkier pool. Skylight
weakens with depth, and caustic detail softens with the distance light travels
through the water to the camera. At the waterline this lets the foreground
steps show colored glints while distant steps fade into haze. Density controls
how quickly that transition happens. The option defaults off. Underwater
Saturation reduces color variation, and Distortion offsets the scene sampling.

Waterline Width is measured in **render-target pixels**, not world metres. Its
color and strength control the tint at the boundary. Width, strength and
refraction also shape the optical lip where the camera crosses the surface.
Foam width and strength control contact detail around intersecting geometry.

The waterline is evaluated per pixel from the displaced boundary and the water
volume at the camera near plane. A camera can see dry and submerged portions of
the same frame. Rendering does not switch the whole frame based on the camera
center or the coarse state component.

## Camera state and events

`WaterCamera` is optional for rendering. Add it when gameplay needs the camera's
water state, an explicit body selection, or debug output.

- `BodyOverride` selects a specific body. Automatic selection is useful with one
  body; use an override where selection is ambiguous.
- `IsUnderwater` tests the camera center against the bounded water volume.
- `State` is `Above`, `Intersecting`, or `Submerged` from center/near-plane samples.
- `Submersion01` is the fraction of five samples inside water. It is a coarse
  gameplay diagnostic, not a percentage of rendered underwater pixels.
- `EnteredWater` and `ExitedWater` are UnityEvents for center crossings.
- `StateChanged` reports changes to the coarse camera state.
- `DebugMode` exposes the underwater mask, surface boundary depth, water path
  length, and caustics visualization.

Use crossing events to connect audio, particles, or a controller from your game.
Those crossing effects are not automatically installed by the package.
`WaterContactProbe` provides object contact hooks independently of the camera.
Its `EnteredWater` and `ExitedWater` UnityEvents pass a `WaterContact` snapshot
containing the body, probe position/velocity, sampled surface, signed depth, and
submerged state. A small hysteresis setting avoids repeated shallow crossings.

## Querying a surface

Use `TrySample` when a point may lie outside the horizontal footprint:

```csharp
using UnityEngine;
using jlinkdev.UnityUtilities.WaterSystem;

public sealed class WaterSurfaceMarker : MonoBehaviour
{
    [SerializeField] private WaterBody water;
    [SerializeField] private float heightOffset = 0.1f;

    private void LateUpdate()
    {
        if (water == null || !water.TrySample(transform.position, water.SurfaceTime, out var sample))
            return;

        Vector3 position = transform.position;
        position.y = sample.Height + heightOffset;
        transform.position = position;
        transform.up = sample.Normal;
    }
}
```

`Contains(point, time)` also checks the animated top and finite bottom of the
volume. `Sample(point, time)` is available for explicit queries where the caller
already controls the footprint. `WaterBody.Find(point)` discovers an active body;
it is not a replacement for a deliberate selection when volumes overlap.

## Buoyancy

Add `WaterBuoyancy` beside a `Rigidbody`. Its local-space float points distribute
upward acceleration and torque across the rigidbody. Put points near the hull
corners; a single point cannot stabilize orientation. `Buoyancy` controls lift
relative to gravity, `FullSubmersionDepth` controls how quickly points reach full
lift, and linear/angular damping reduce submerged motion. Forces are applied in
physics updates and are independent of rigidbody mass.

The component does not change gravity, mass, drag settings, constraints, or
interpolation on your rigidbody. Tune the rigidbody and collision geometry for
your game. It skips disabled, unsupported, or out-of-bounds bodies. Kinematic
rigidbodies do not receive forces. This is a practical floating-prop model, not
fluid displacement, a boat controller, or a swimming implementation.

## Rendering scope and cost

`WaterParticles` provides an optional suspended-particle cloud. Assign a
`FollowTarget` (usually the viewing camera), `BodyOverride`, count, box radius,
particle size, drift, and color. The helper owns its particle system/material
and clips particles against the animated finite body. It is decorative and
does not simulate bubbles, fluid transport, or surface splashes.

The renderer selects one body for each camera. An early `SurfaceInputPass`
requests opaque color and depth before transparent water is drawn, so surface
refraction has valid inputs. A displaced boundary draw and a full-screen
underwater composite are added to the normal surface draw. The composite runs
before post-processing so the normal URP post stack can process the result.
A Scene View option is exposed on the renderer feature. Preview, reflection,
overlay, and XR cameras are skipped.

Finite bounds clip the water volume; the camera is not considered underwater
outside the rectangle or below its bottom. Multiple visible bodies share no
global wave settings, but the underwater composite handles only the selected
body. No claim of full stacked-camera or multi-volume compositing support is
made in this release.

The generated mesh covers the top surface. The finite sides and bottom bound
underwater classification and optical path length; they are not rendered walls.
Use terrain or opaque pool geometry to contain the visible body. Underwater
attenuation follows the first water segment along each viewing ray, rather than
integrating repeated entries and exits through several wave crests.

The boundary uses a full-resolution R32F target and D32 depth attachment; the
composite writes a full-resolution color target. Opaque color/depth inputs also
carry URP's copy and storage costs. These are architectural costs, not measured
frame-time or memory budgets.

Render cost scales with screen resolution and grid resolution. Reduce the grid
only after verifying the shortest wave silhouette. Profile strength zeroes
disable visual contributions but do not necessarily eliminate pass cost. Measure
the exact target hardware before establishing a production budget. The
[validation record](validation.md) includes a fixed-camera comparison of both
caustic effects in the Water Laboratory player.

The four-slice caustic texture uses about 3 MiB at 384 × 384 in uncompressed
RGBA8 with mipmaps. Each submerged receiver samples two depth slices. The dry
wall pass evaluates nearby wave groups and their shadows in Wave Driven mode.
Art Directed mode evaluates the assigned patch volumes. Smooth, reflective water also
traces nearby opaque depth before blending into the environment probe.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| Surface visible, underwater effects missing | Correct renderer data, active feature, Render Graph enabled, base camera |
| Laboratory lighting differs from the sample views | Use the Laboratory Camera in Game view. Check its Water Renderer selection, post-processing, and the shadow settings on the active URP asset. |
| Wrong body selected | Assign `WaterCamera.BodyOverride`; one volume is composited |
| Mesh and physics disagree | Identity world rotation/scale, shared profile, adequate grid resolution |
| Submerged caustics missing | Check for opaque geometry below the water, a main directional light, and positive Caustics Strength. Use the Caustics debug view to inspect coverage. |
| Dry wall caustics missing | Check Reflected Caustics Layers and Strength. In Art Directed mode, check the patch list, depth and local Z direction. In Wave Driven mode, check that sunlight reaches the water and that reflected rays can reach the wall within the fade height. |
| Shoreline foam missing | Check for opaque geometry intersecting the surface and increase Foam Width or Strength. |
| Transparent props disappear or tint incorrectly | The water surface writes depth, and refraction uses opaque scene color/depth; integrate transparent content explicitly |
| Floating prop sinks or tips | Float point placement, lift strength, constraints, collision geometry, depth bounds |
| Waterline looks stepped | Increase mesh resolution and inspect the shortest wave wavelength |

Record visual failures separately from compile and test results. The
[validation record](validation.md) states the current evidence and remaining gaps.
