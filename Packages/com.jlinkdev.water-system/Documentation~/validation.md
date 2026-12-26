# Validation record

Version `0.1.0` is in development. The following checks cover the Water
Laboratory in Unity on Windows.

## Tested configuration

| Setting | Observed value |
| --- | --- |
| Editor | Unity `6000.0.58f1` |
| Render pipeline | URP `17.0.4`, Render Graph, forward Universal Renderer |
| Operating system | Windows 11, build `10.0.26200`, 64-bit |
| Graphics | Direct3D 11, NVIDIA GeForce RTX 2060 SUPER |
| Color and samples | Linear for the host Game views and player, with 4× MSAA on the host URP asset. Gamma with 1 sample for the earlier sample-pipeline player. |
| Player | Windows x64 Development build, Mono backend |
| Automated test framework | Unity Test Framework `1.5.1` |
| Water scope | One finite, horizontal body and one base camera |

The package declares Unity `6000.0` and URP `17.0.3`. The validation project's
`17.0.3` request resolved to `17.0.4`.

## Art-directed wall lighting

The Laboratory uses eight editable patches to carry reflected light across
the wall panels and around the pool corner. The Art Directed, Wave Driven,
wall-lighting-disabled and zero-dispersion captures used the same camera pose
and wave time in a 1600 × 900 Linear Game view.

In a 312 × 140 crop of shaded slate behind the cases, enabling the authored
wall light at the Calm profile's strength of 0.16 raised display luminance by
more than five levels in 12.5% of pixels. Halving the profile strength from
0.32 left 56% of the former light contribution on previously lit pixels in
this crop after tonemapping. Within a 563 × 264 rear-wall crop, 11.5% of
pixels cleared the same threshold. Of those lit pixels, full
dispersion shifted red relative to blue by more than seven levels toward warm
in 27.8% and toward cool in 11.5%, compared with zero dispersion.

Repeating the capture reproduced the same frame pixel for pixel. The 790 × 175
submerged floor crop matched the earlier sample. Five further wave phases
and the Above and Below stations were captured.

## Foreground color and underwater visibility

The first concept close-up and the previous Game view close-up were located
in their full-resolution images. The same stair tread was evaluated in the
updated 1600 × 900 Linear Game view. Across three wave phases, bright gold
covered 4.5–5.0% of the tread crop. It covered 4.7% in the concept crop and
0.2% in the earlier Game view crop. The mask counts bright, warm pixels in
the displayed image. The updated tread shows distinct blue and cyan beside
the gold, with somewhat broader bands than the reference. At zero dispersion
the glints return to neutral.

At a 384 × 216 thumbnail, bright detail on the distant pool floor measured
47 levels in the earlier Waterline view and 16 with the sample's updated
Calm profile. The concept measured 12. This compares the 95th percentile of
the local brightness above a two-pixel Gaussian blur in the same part of each
image. All values use an 8-bit brightness scale. The near treads and darker
pillar faces remained distinct. At zero density, enabling depth-dependent
scattering produced an identical rendered frame.

Eight pairs of Wave Driven wall captures held the camera and wave phase fixed while
toggling reflected caustics. Over three seconds, the light moved between
panels, rose above the rail and broke into smaller crossings. In the
earlier Waterline frame, 17.4% of the 540 × 262 rear-wall crop brightened
by more than eight levels of mean RGB. A separate capture confirmed the
Laboratory Camera's Water Renderer in slot 1 and its grading volume.

## Earlier Waterline reflection and caustic checks

Fixed-camera Linear Game views compared both sides of the water surface before
and after the reflection change. With the same test water coefficients and
exposure, median display luminance on the air-facing surface rose from 57 to
82 on an 8-bit scale. On the underside it rose from 52 to 74. Additional views
covered an orthographic camera, oblique camera angles, the rougher Stylized
profile, and zero refraction and detail.

The 384 × 384 caustic texture reproduced byte for byte from its generator. The
mean irradiance of its 16 channels ranged from 0.999 to 1.000 after encoding,
rounded to three decimal places. Direct3D 11 shader compilation covered the surface, underwater
composite, and reflected-light passes.

That revision of the sample was captured at all three stations in the Linear host
pipeline. At Waterline, the camera and wave phase were held fixed for the
following 1600 × 900 comparisons.

| Capture comparison | Result |
| --- | --- |
| Reflected light enabled and disabled above the rear railing | 21.5% of a 540 × 262 wall crop gained more than 8 levels of mean RGB. |
| Both caustic effects enabled and disabled | 28,705 pixels in a 762 × 229 floor and stair crop gained more than 28 levels in at least one color channel. |
| Full dispersion and zero dispersion | In 74.9% of those lit pixels, the changes in at least two color channels differed by more than 12 levels. |

The Laboratory Camera selected Water Renderer in slot 1 and its own grading
volume. A separate camera used the host's default Project Renderer. One
earlier experimental editor startup showed a red cast on dry surfaces with
caustics disabled. Four diagnostic restarts and the published Game views
rendered normally. The cause of that isolated cast was undetermined.

## Earlier Waterline lighting checks

| Check | Observation |
| --- | --- |
| Package tests | 27 EditMode and 8 PlayMode tests passed in the Linear host, including color binding through both render paths and the neutral focus channel used at zero dispersion. |
| Package Manager sample | Import checks covered 464 scene components and 146 dependencies. The Laboratory Camera selected the imported Water Renderer in slot 1 and its own grading. A second camera used the default Project Renderer. |
| Linear host brightness | The repository's Project Render Pipeline reproduced the dark water. With camera exposure held fixed, correcting the profile-color conversion raised mean RGB on the submerged left wall from (0, 25, 34) to (0, 82, 93), and on the floor from (11, 63, 71) to (11, 101, 110), measured in 8-bit Game view captures. |
| Color binding | Floating-point GPU readback of the Linear fog color returned (0.00334, 0.20490, 0.25295) through both the material and property block. The earlier property block value was (0.00026, 0.03465, 0.05207). |
| Dry wall reflection | At a fixed Waterline frame in Linear, the earlier wall light brightened 0.1% of a 528 × 229 crop above the right railing by more than 8 levels of mean RGB. The revised projection at strength 1.45 and height 6.5 m reached 13.6% with the sample pipeline, 13.0% in the host Game view, and 12.9% in the standalone host player. Each comparison used a matching capture with the wall effect disabled. |
| Submerged color separation | With waves frozen in a 1600 × 900 Gamma Game view, the share of caustic-lit floor and step samples showing at least 12 levels of red–blue change at full dispersion relative to zero rose from 18% to 52%. The revised pattern reached 70% in the Linear Game view. |

In that revision's Game view, 14.7% of a 540 × 255 crop on the dry right wall
brightened by more than 8 levels of mean RGB when reflected caustics were
enabled. In a foreground floor and stair crop, 39,243 pixels brightened by
over 28 levels in at least one channel when caustics were enabled. Of those,
78% changed red minus blue by over 12 levels when switching from zero to
full dispersion. These on/off pairs share the same camera and wave phase.

The Windows Development player used the same shaders and caustic settings
before the final slate and sandstone tint adjustment. It used a copy of the repository's Project Render
Pipeline settings with the Laboratory Camera on Water Renderer, slot 1. The
copy used URP 17.0.4's asset serialization version to build in Unity 6000.0.
At 1600 × 900 on the RTX 2060 SUPER, four blocks of frozen Waterline frames
ran in off/on/on/off order after the realtime probe had rendered.

| Both caustic effects | Distinct GPU frames | Median whole-frame GPU time | 95th percentile |
| --- | ---: | ---: | ---: |
| Disabled | 181 | 1.54 ms | 2.40 ms |
| Enabled | 188 | 1.71 ms | 2.52 ms |

The two enabled blocks had medians of 1.74 and 1.66 ms. In the diagnostic
player, Unity reported a native temporary allocation in URP camera culling
and two 48-byte temporary allocations at shutdown.

## Earlier courtyard sample validation

These checks used the earlier Water Laboratory, the included Water Pipeline
and Gamma color space. The scene used realtime lights and a realtime
reflection probe with baked GI disabled.

| Check | Result |
| --- | --- |
| Repository | 16 packages and 21 registered samples passed structural validation, including source and distributable sample agreement. |
| Package tests | All 26 EditMode tests and all 8 PlayMode tests passed, including the reflected-light shader and the linear three-slice caustic texture. |
| Camera controls | An additional PlayMode test clicked the imported UI buttons, redirected a transition in flight, and checked waterline tracking with the scene's 0.22 m near clip. |
| Clean Package Manager import | The packaged sample imported into a separate project. The checks cover scene components and dependencies, case meshes, shared materials and fixtures, station controls, and realtime lighting. Each of the five marker diffusers must retain HDR emission and sit inside both stone lips on all four sides. |
| Windows player | All three stations rendered after physics warm-up. The three cases passed the flotation and upright checks. The camera reported Above, Intersecting, and Submerged at the respective stations. |
| CPU and GPU waterline | Zero mismatches across 14,033 compared pixels in the editor render smoke. The standalone check also compares its curved split against CPU samples. |
| Surface optics | The imported sample produced a mean absolute RGB change of 0.262 when absorption and tint changed. Reversing triangle order at grazing incidence produced zero pixel difference. |
| Finite optical path | In a pool 5 m deep, red-channel readback fell from 0.537 at 6 m to 0.325 at 12 m along the viewing ray. When both receivers lay beyond the side wall, the two readings were both 0.624. |
| Caustics in the Windows player | At the frozen Waterline station, enabling caustics brightened 114,420 pixels by more than 3/255 in at least one color channel in the bottom 360 rows. |

In that earlier 1600 × 900 Windows Development player, median whole-frame GPU time was
1.59 ms with both caustic effects disabled (204 frames) and 1.67 ms with them
enabled (186 frames). The 95th percentiles were 1.74 and 1.90 ms. Unity's frame
timing manager measured the same stationary view on the RTX 2060 SUPER, across
four test blocks in off/on/on/off order. The two enabled blocks had medians
of 1.73 and 1.56 ms. This timing predates the revised caustic projections.

## Initial package validation

These results record the first Water Laboratory scene and its initial package archive.

| Check | Result and scope |
| --- | --- |
| Package structure | PASS: repository validator checked 8 packages and 10 registered samples; `git diff --check` passed |
| EditMode tests | PASS: 24 tests covering wave sampling, grid topology, finite bounds, resource ownership, interaction events, camera state, and shader resource packaging |
| PlayMode tests | PASS: 8 tests covering buoyancy, mass independence, finite-volume behavior, runtime lifecycle, and particle ownership |
| Editor render smoke | PASS: dry, submerged, curved split, orthographic, rolled, outside-footprint, and below-bottom masks |
| CPU/GPU mask agreement | PASS: 0 mismatches across 13,551 compared pixels in the curved split case |
| Surface depth and self-occlusion | PASS: absorption/color control produced a mean RGB change of 0.2909; reversing triangle submission order at grazing incidence produced zero pixel difference |
| Standalone build and run | PASS: Windows x64 Development Mono player built and executed |
| Player physics smoke | PASS: three floating props remained valid through at least three seconds of both real time and simulated time |
| Player shaders and logs | PASS: all four water shaders supported; zero reported runtime errors |
| Player mask agreement | PASS: 0 mismatches across 13,551 compared pixels |
| Clean package consumer | PASS: candidate tarball installed into a separate project and Water Laboratory imported through the Package Manager sample API; 220 components and 97 dependencies checked |

The clean consumer check found no missing scripts, required references, shaders,
profiles, or pipeline assets, and no dependency on host `Assets/PackageDevelopment`
content. It also verified the renderer feature, post-processing resources, and
the sample's ACES Volume. That is an import/reference check; it does not repeat
the full player run in the consumer project. A final archive import is a separate
handoff check and must be rerun whenever the packaged artifact changes.

Mask comparisons sample the camera near plane against CPU surface queries. The
test excludes points within 3 mm of the boundary to allow for coverage antialiasing.
The 320 × 180 diagnostic masks use frozen waves for repeatability.

## Captured sample views

These 1600 × 900 Linear Game views use the repository's Project Render
Pipeline. The Laboratory Camera selects Water Renderer in slot 1 and uses
Calm water, live waves and buoyancy, ambient occlusion, ACES tonemapping and
bloom. The Project Renderer remains the default renderer.

![Above-water Water Laboratory view](Images/above-water.png)

![Waterline with dry and submerged regions in one frame](Images/waterline.png)

![Underwater absorption, caustics, and submerged geometry](Images/underwater.png)

## Reproduce from the source repository

Use a disposable project so validation does not interrupt another open editor or
replace the open scene. Host helpers are intentionally
outside the distributable package; the paths here are repository paths.

1. Install this package, Sample Framework, and URP, enable Render Graph, and add the water package name to
   the manifest's `testables` array. Use Unity Test Framework `1.5.1` for the
   recorded configuration. Retain the default Unity cube-copy, blur, and blend
   shaders in the test project's Graphics settings for realtime probe captures.
   Run EditMode and PlayMode tests through Unity Test
   Runner or `-runTests -testPlatform EditMode` / `PlayMode` with `-testResults`.
2. Copy the source authoring folder
   `Assets/PackageSamples/com.jlinkdev.water-system/Water Laboratory` to the same path in the
   isolated project. Copy `WaterSystemDevelopmentBuilder.cs`, `WaterLaboratoryCourtyard.cs`,
   `SampleScenePresentation.cs`, and `PackageSamplePublisher.cs` from
   `Assets/PackageDevelopment/Editor` into an Editor folder. Run
   `jlinkdev.UnityUtilities.WaterSystem.Development.WaterSystemDevelopmentBuilder.BuildAll`.
   The builder opens a new scene and publishes its generated sample into the
   installed package, so reference the writable local package in this checkout and put Python 3.9 or newer on PATH.
3. Copy `Assets/PackageDevelopment/Editor/WaterSystemValidation.cs`. Invoke
   `jlinkdev.UnityUtilities.WaterSystem.Development.WaterSystemValidation.RenderSmoke`
   with Direct3D 11. This asynchronous method exits Unity after capture; omit
   `-quit`. It writes `WaterValidationCaptures/results.txt` and PNGs.
4. Copy `Assets/PackageDevelopment/WaterSystem/Validation/WaterPlayerSmoke.cs`
   and include the Image Conversion and Screen Capture modules. Invoke
   `WaterSystemValidation.BuildPlayer` in the same namespace. This host helper
   builds the scene with the isolated project's active URP configuration. Run
   `Builds/WaterLaboratory.exe -water-smoke -water-output <absolute-output-directory>`
   on a desktop where the player can present frames. The check captures all three
   stations after the realtime probe is ready, compares submerged caustics on and
   off in a frozen view, then verifies the waterline mask.
5. For archive consumption, create another clean project, install the `.tgz`,
   and copy only
   `Assets/PackageDevelopment/Editor/WaterPackageImportValidation.cs` into its
   `Assets/Editor`. Invoke `WaterPackageImportValidation.ImportSample`, allow the
   imported scripts to compile, then invoke `VerifyImportedSample` in a separate
   editor invocation. Both methods use the development namespace above. Reports
   are `WaterImportedSamplePath.txt` and `WaterPackageImportValidation.txt`.

## Remaining validation

- Compatibility checks are outstanding for the exact minimum URP `17.0.3`,
  other graphics APIs, operating systems, and player backends.
- GPU timings cover the Waterline station on one GPU. Long-duration memory
  behavior, the native allocation warnings, and large-scene costs need further investigation.
- Scene unloading, additive scenes, and alternate project settings remain to be tested.
- The surface writes depth for wave self-occlusion. Transparent content behind
  the interface requires project-specific integration and separate validation;
  the packaged scene's refraction/depth receivers are opaque.
- XR, overlay-camera composition, multiple simultaneously composited water
  volumes, and external water shaders are outside this version's supported scope.

Before publishing a new archive, repeat the import check, review slow animated
crossings and opaque occlusion in the intended game, and measure the target hardware.
